using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;

namespace Game.Network.Policy;

public sealed class FlashPolicyServer(IPAddress address, int port, ILogger<FlashPolicyServer> logger)
{
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(5);

    private readonly TcpListener _listener = new(address, port);
    private readonly CancellationTokenSource _stopping = new();

    private Task _acceptLoop = Task.CompletedTask;

    public IPEndPoint LocalEndPoint => (IPEndPoint)_listener.LocalEndpoint;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _listener.Start();
        _acceptLoop = AcceptConnectionsAsync();

        logger.LogInformation("Flash policy server started on {Address}:{Port}", address, port);

        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _stopping.CancelAsync();
        _listener.Stop();

        await _acceptLoop.WaitAsync(cancellationToken);

        logger.LogInformation("Flash policy server stopped");
    }

    private async Task AcceptConnectionsAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            Socket socket;

            try
            {
                socket = await _listener.AcceptSocketAsync(_stopping.Token);
            }
            catch (Exception ex) when (_stopping.IsCancellationRequested && ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }
            catch (SocketException ex)
            {
                logger.LogWarning(ex, "Failed to accept a Flash policy connection");
                continue;
            }

            _ = ServeConnectionAsync(socket);
        }
    }

    private async Task ServeConnectionAsync(Socket socket)
    {
        var remoteEndPoint = socket.RemoteEndPoint;

        using (socket)
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token))
        {
            timeout.CancelAfter(ConnectionTimeout);

            try
            {
                if (await FlashPolicy.ServeAsync(socket, ReadOnlyMemory<byte>.Empty, timeout.Token))
                {
                    logger.LogDebug("Served the Flash policy to {RemoteEndPoint}", remoteEndPoint);
                }
                else
                {
                    logger.LogWarning("Closing {RemoteEndPoint} on the policy port: not a policy request", remoteEndPoint);
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                logger.LogDebug(ex, "Flash policy connection from {RemoteEndPoint} ended early", remoteEndPoint);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error serving the Flash policy to {RemoteEndPoint}", remoteEndPoint);
            }
        }
    }
}
