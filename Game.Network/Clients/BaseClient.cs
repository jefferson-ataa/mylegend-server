using System.Net;
using System.Net.Sockets;
using Game.Network.Processing;
using Game.Network.Server;
using Microsoft.Extensions.Logging;

namespace Game.Network.Clients;

public class BaseClient
{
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
