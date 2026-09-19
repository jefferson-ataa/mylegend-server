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

    protected IPAddress Address { get; } = address;

    protected int Port { get; } = port;

    protected int TransportBufferSize { get; } = transportBufferSize;

    protected ILoggerFactory LoggerFactory { get; } = loggerFactory;

    protected ClientDataProcessor DataProcessor { get; } =
        new(loggerFactory.CreateLogger<ClientDataProcessor>());

    public virtual Task StartAsync(CancellationToken cancellationToken)
    {
        _listener.Start();

        _ = AcceptConnectionsAsync(cancellationToken);

        return Task.CompletedTask;
    }

    public virtual Task StopAsync(CancellationToken cancellationToken)
    {
        _listener.Stop();

        return Task.CompletedTask;
    }

    protected virtual BaseClient GetNewClient(TcpClient client) =>
        new(this, client, TransportBufferSize, LoggerFactory.CreateLogger<BaseClient>(), DataProcessor);

    private async Task AcceptConnectionsAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(cancellationToken);

                if (!TryAddClient(client))
                {
                    client.Dispose();
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private bool TryAddClient(TcpClient client)
    {
        var connectedClient = _clientPool.TryAdd(() =>
        {
            var created = GetNewClient(client);

            created.OnDisconnected += HandleClientDisconnected;

            return created;
        });

        if (connectedClient is null)
        {
            return false;
        }

        _ = connectedClient.ReceiveAsync();

        return true;
    }

    private void HandleClientDisconnected(BaseClient client)
    {
        client.OnDisconnected -= HandleClientDisconnected;

        _clientPool.Remove(client.Id);
    }
}
