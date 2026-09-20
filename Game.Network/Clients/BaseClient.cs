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

    // Deliberately never disposed: Disconnect() can run concurrently with an in-flight
    // EncryptAndWriteAsync (e.g. a broadcast from another connection writing to this client at the
    // exact moment its own receive loop hits EOF). Disposing here could make that send's Release()
    // throw ObjectDisposedException, masking the real (and expected) socket error. WaitAsync-only
    // usage never allocates the underlying OS wait handle, so skipping Dispose costs nothing here.
    private readonly SemaphoreSlim _sendLock = new(1, 1);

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

    // Both directions swap together, atomically from the caller's point of view: the protocol
    // trades one 8-byte key for both send and receive the moment the client's ekeys are parsed
    // (Docs/04-handshake-login.md). The server's first reply already has to go out under the new
    // key - swapping only one direction, or swapping late, desyncs the connection immediately.
    public void SetEncryptionKeys(ReadOnlySpan<byte> key)
    {
        _sendCipher.SetKey(key);
        DataProcessor.SetReceiveKey(key);
    }

    // Not async itself: ReadOnlySpan<byte> cannot be a parameter of an async method (the compiler
    // would need to persist it across an await in a heap-allocated state machine, and a ref struct
    // can't live there). All span work happens synchronously here - building the plaintext packet
    // touches no shared state, so it doesn't need the send lock. Only the resulting byte[] crosses
    // the await boundary, inside EncryptAndWriteAsync below.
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

        return EncryptAndWriteAsync(packet, cancellationToken);
    }

    // Guarded by _sendLock: the stream cipher's key advances byte by byte as it encrypts, and
    // NetworkStream itself isn't safe for concurrent writers either. Two overlapping calls without
    // this lock would silently corrupt the key - not throw, just leave every packet after that
    // point undecryptable by the client. SemaphoreSlim rather than `lock`, because the critical
    // section spans an await and Monitor (what `lock` uses) is thread-affine - the continuation
    // after WriteAsync can resume on a different thread than the one that entered.
    private async Task EncryptAndWriteAsync(byte[] packet, CancellationToken cancellationToken)
    {
        await _sendLock.WaitAsync(cancellationToken);

        try
        {
            // Safe in place: StreamCipher.Encrypt keeps the previous ciphertext byte in a local
            // variable and never reads back from the output span.
            _sendCipher.Encrypt(packet, packet);

            var stream = Client.GetStream();

            await stream.WriteAsync(packet, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }
        finally
        {
            _sendLock.Release();
        }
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
