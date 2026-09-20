using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Server;
using Game.Server.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Game.Server;

public sealed class GameServer(ILogger<GameServer> logger, ILoggerFactory loggerFactory, ServerSettings settings)
    : BaseServer(
        settings.Address,
        settings.Port,
        settings.MaxConnectedClients,
        settings.TransportBufferSize,
        loggerFactory)
{
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await base.StartAsync(cancellationToken);

        logger.LogInformation("Game server started on {Address}:{Port}", settings.Address, settings.Port);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        logger.LogInformation("Game server stopped");
    }

    protected override BaseClient GetNewClient(TcpClient client, ClientDataProcessor processor) =>
        new GameClient(
            this,
            client,
            TransportBufferSize,
            LoggerFactory.CreateLogger<GameClient>(),
            processor);

    protected override ClientDataProcessor GetNewDataProcessor() =>
        new GameClientDataProcessor(LoggerFactory.CreateLogger<GameClientDataProcessor>(), TransportBufferSize);
}
