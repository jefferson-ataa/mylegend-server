using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;
using Game.Network.Policy;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Network.Server;
using Microsoft.Extensions.Logging;

namespace Game.Network.Clients;

public class BaseClient
{
    private static readonly TimeSpan PolicyTimeout = TimeSpan.FromSeconds(5);

    private readonly StreamCipher _sendCipher = new();

    private readonly Channel<OutboundItem> _outbound =
        Channel.CreateUnbounded<OutboundItem>(new UnboundedChannelOptions { SingleReader = true });

    private readonly CancellationTokenSource _connectionAborted = new();

    private int _disconnected;

    public BaseClient(
        BaseServer server,
        TcpClient client,
        int transportBufferSize,
        ILogger logger,
        ClientDataProcessor dataProcessor)
    {
        Server = server;
        Client = client;
        Logger = logger;
        DataProcessor = dataProcessor;
        Buffer = new byte[transportBufferSize];
        ConnectionAborted = _connectionAborted.Token;

        RemoteEndPoint = client.Client.RemoteEndPoint;

        Logger.LogInformation("Client {ClientId} connected from {RemoteEndPoint}", Id, RemoteEndPoint);

        _ = SendLoopAsync();
    }

    public event Action<BaseClient>? OnDisconnected;

    public Guid Id { get; } = Guid.NewGuid();

    public EndPoint? RemoteEndPoint { get; }

    public bool IsConnected => Volatile.Read(ref _disconnected) == 0;

    public CancellationToken ConnectionAborted { get; }

    protected BaseServer Server { get; }

    protected TcpClient Client { get; }

    protected ILogger Logger { get; }

    protected ClientDataProcessor DataProcessor { get; }

    protected byte[] Buffer { get; }

    public virtual async Task ReceiveAsync()
    {
        try
        {
            var stream = Client.GetStream();
            var firstRead = true;

            while (true)
            {
                var bytesRead = await stream.ReadAsync(Buffer, ConnectionAborted);

                if (bytesRead == 0)
                {
                    break;
                }

                if (firstRead)
                {
                    firstRead = false;

                    if (FlashPolicy.IsRequestStart(Buffer.AsSpan(0, bytesRead)))
                    {
                        await ServePolicyAsync(bytesRead);
                        break;
                    }
                }

                await DataProcessor.ProcessAsync(this, Buffer.AsMemory(0, bytesRead));
            }
        }
        catch (OperationCanceledException) when (ConnectionAborted.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            Logger.LogDebug(ex, "Read loop for client {ClientId} ended with a socket error", Id);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Read loop for client {ClientId} at {RemoteEndPoint} failed unexpectedly", Id, RemoteEndPoint);
        }
        finally
        {
            Disconnect();
        }
    }

    public void SetEncryptionKeys(ReadOnlySpan<byte> key)
    {
        if (key.Length != StreamCipher.KeySize)
        {
            throw new ArgumentException($"Key must be exactly {StreamCipher.KeySize} bytes long", nameof(key));
        }

        _outbound.Writer.TryWrite(OutboundItem.ForKey(key.ToArray()));
        DataProcessor.SetReceiveKey(key);
    }

    public Task SendAsync(ushort code, ReadOnlySpan<byte> body, int clientId = 0, int extend1 = 0, int extend2 = 0)
    {
        var length = PacketHeader.Size + body.Length;

        if (length > ushort.MaxValue)
        {
            throw new ArgumentException($"Packet body is too large: {body.Length} bytes", nameof(body));
        }

        var packet = new byte[length];

        PacketHeader.Write(packet, code, clientId, body, extend1, extend2);

        var checksum = PacketHeader.ComputeChecksum(packet);
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(4), checksum);

        var item = OutboundItem.ForPacket(packet);

        if (!_outbound.Writer.TryWrite(item))
        {
            Logger.LogDebug("Dropping code {Code} for client {ClientId}: the connection is closed", code, Id);
            item.Completion!.TrySetCanceled();
        }

        return item.Completion!.Task;
    }

    public virtual void Disconnect()
    {
        if (Interlocked.Exchange(ref _disconnected, 1) == 1)
        {
            return;
        }

        _outbound.Writer.TryComplete();
        _connectionAborted.Cancel();
        Client.Close();

        Logger.LogInformation("Client {ClientId} disconnected from {RemoteEndPoint}", Id, RemoteEndPoint);

        OnDisconnected?.Invoke(this);
    }

    private async Task SendLoopAsync()
    {
        try
        {
            await foreach (var item in _outbound.Reader.ReadAllAsync(ConnectionAborted))
            {
                if (item.Key is not null)
                {
                    _sendCipher.SetKey(item.Key);
                    continue;
                }

                try
                {
                    _sendCipher.Encrypt(item.Packet, item.Packet);

                    await Client.GetStream().WriteAsync(item.Packet, ConnectionAborted);

                    item.Completion!.TrySetResult();
                }
                catch (Exception ex)
                {
                    item.Completion!.TrySetException(ex);
                    throw;
                }
            }
        }
        catch (OperationCanceledException) when (ConnectionAborted.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
            Logger.LogDebug(ex, "Send loop for client {ClientId} ended with a socket error", Id);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Send loop for client {ClientId} at {RemoteEndPoint} failed unexpectedly", Id, RemoteEndPoint);
        }
        finally
        {
            Disconnect();

            while (_outbound.Reader.TryRead(out var pending))
            {
                pending.Completion?.TrySetCanceled();
            }
        }
    }

    private async Task ServePolicyAsync(int bytesRead)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ConnectionAborted);
        timeout.CancelAfter(PolicyTimeout);

        if (await FlashPolicy.ServeAsync(Client.Client, Buffer.AsMemory(0, bytesRead), timeout.Token))
        {
            Logger.LogInformation("Served the Flash policy to client {ClientId} on the game port", Id);
        }
        else
        {
            Logger.LogWarning("Client {ClientId} sent text that is not a policy request, dropping it", Id);
        }
    }

    private readonly record struct OutboundItem(byte[] Packet, byte[]? Key, TaskCompletionSource? Completion)
    {
        public static OutboundItem ForPacket(byte[] packet) =>
            new(packet, null, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));

        public static OutboundItem ForKey(byte[] key) => new([], key, null);
    }
}
