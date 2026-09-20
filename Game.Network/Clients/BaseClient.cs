using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Network.Server;
using Microsoft.Extensions.Logging;

namespace Game.Network.Clients;

public class BaseClient
{
    private readonly StreamCipher _sendCipher = new();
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

        // Captured up front because RemoteEndPoint is no longer readable once the socket closes.
        RemoteEndPoint = client.Client.RemoteEndPoint;

        Logger.LogInformation("Client {ClientId} connected from {RemoteEndPoint}", Id, RemoteEndPoint);
    }

    public event Action<BaseClient>? OnDisconnected;

    public Guid Id { get; } = Guid.NewGuid();

    public EndPoint? RemoteEndPoint { get; }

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

            while (true)
            {
                var bytesRead = await stream.ReadAsync(Buffer);

                if (bytesRead == 0)
                {
                    break;
                }

                DataProcessor.Process(this, Buffer.AsSpan(0, bytesRead));
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            Logger.LogDebug(ex, "Read loop for client {ClientId} ended with a socket error", Id);
        }

        Disconnect();
    }

    // TODO: not safe for concurrent calls - the stream cipher's state advances byte by byte, so two
    // overlapping sends on the same connection would silently corrupt the key, not throw. Fine for
    // now since nothing calls this from outside the single-threaded receive loop yet.
    // Not async itself: ReadOnlySpan<byte> cannot be a parameter of an async method (the compiler
    // would need to persist it across an await in a heap-allocated state machine, and a ref struct
    // can't live there). All span work happens synchronously here; only the resulting byte[]
    // crosses the await boundary, inside WriteAsync below.
    public Task SendAsync(ushort code, ReadOnlySpan<byte> body, int clientId = 0, int extend1 = 0, int extend2 = 0, CancellationToken cancellationToken = default)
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

        // Safe in place: StreamCipher.Encrypt keeps the previous ciphertext byte in a local
        // variable and never reads back from the output span.
        _sendCipher.Encrypt(packet, packet);

        return WriteAsync(packet, cancellationToken);
    }

    private async Task WriteAsync(byte[] packet, CancellationToken cancellationToken)
    {
        var stream = Client.GetStream();

        await stream.WriteAsync(packet, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    public virtual void Disconnect()
    {
        // The read loop and an external caller can both reach this, so only the first one wins.
        if (Interlocked.Exchange(ref _disconnected, 1) == 1)
        {
            return;
        }

        Client.Close();

        Logger.LogInformation("Client {ClientId} disconnected from {RemoteEndPoint}", Id, RemoteEndPoint);

        OnDisconnected?.Invoke(this);
    }
}
