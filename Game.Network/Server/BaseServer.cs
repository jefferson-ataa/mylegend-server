using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Processing;
using Microsoft.Extensions.Logging;

namespace Game.Network.Server;

public class BaseServer(
    IPAddress address,
    int port,
    int maxConnectedClients,
    int transportBufferSize,
    ILoggerFactory loggerFactory)
{
    private readonly TcpListener _listener = new(address, port);
    private readonly ClientPool _clientPool = new(maxConnectedClients);
    private readonly CancellationTokenSource _stopping = new();

    private readonly ConcurrentDictionary<Guid, Task> _receiveLoops = new();

    private Task _acceptLoop = Task.CompletedTask;

    public IPEndPoint LocalEndPoint => (IPEndPoint)_listener.LocalEndpoint;

    protected IPAddress Address { get; } = address;

    protected int Port { get; } = port;

    protected int TransportBufferSize { get; } = transportBufferSize;

    protected ILoggerFactory LoggerFactory { get; } = loggerFactory;

    private ILogger Logger { get; } = loggerFactory.CreateLogger<BaseServer>();

    public virtual Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _listener.Start();
        _acceptLoop = AcceptConnectionsAsync();

        return Task.CompletedTask;
    }

    public virtual async Task StopAsync(CancellationToken cancellationToken)
    {
        await _stopping.CancelAsync();
        _listener.Stop();

        await _acceptLoop.WaitAsync(cancellationToken);

        foreach (var client in _clientPool.Snapshot())
        {
            client.Disconnect();
        }

        await Task.WhenAll(_receiveLoops.Values).WaitAsync(cancellationToken);
    }

    protected virtual BaseClient GetNewClient(TcpClient client, ClientDataProcessor processor) =>
        new(this, client, TransportBufferSize, LoggerFactory.CreateLogger<BaseClient>(), processor);

    protected virtual ClientDataProcessor GetNewDataProcessor() =>
        new(LoggerFactory.CreateLogger<ClientDataProcessor>(), TransportBufferSize);

    private async Task AcceptConnectionsAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            TcpClient client;

            try
            {
                client = await _listener.AcceptTcpClientAsync(_stopping.Token);
            }
            catch (Exception ex) when (_stopping.IsCancellationRequested && ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }
            catch (SocketException ex)
            {
                Logger.LogWarning(ex, "Failed to accept a connection");
                continue;
            }

            if (!TryAddClient(client))
            {
                client.Dispose();
            }
        }
    }

    private bool TryAddClient(TcpClient client)
    {
        var connectedClient = _clientPool.TryAdd(() =>
        {
            var created = GetNewClient(client, GetNewDataProcessor());

            created.OnDisconnected += HandleClientDisconnected;

            return created;
        });

        if (connectedClient is null)
        {
            return false;
        }

        var id = connectedClient.Id;
        var receiveLoop = connectedClient.ReceiveAsync();

        _receiveLoops[id] = receiveLoop;
        _ = receiveLoop.ContinueWith(_ => _receiveLoops.TryRemove(id, out Task? _), TaskScheduler.Default);

        return true;
    }

    private void HandleClientDisconnected(BaseClient client)
    {
        client.OnDisconnected -= HandleClientDisconnected;

        _clientPool.Remove(client.Id);
    }
}
