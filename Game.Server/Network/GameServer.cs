using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Policy;
using Game.Network.Processing;
using Game.Network.Server;
using Game.Server.Infrastructure;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Network;

public sealed class GameServer(
    ILogger<GameServer> logger,
    ILoggerFactory loggerFactory,
    ServerSettings settings,
    PacketHandlerRegistry registry)
    : BaseServer(
        settings.Address,
        settings.Port,
        settings.MaxConnectedClients,
        settings.TransportBufferSize,
        loggerFactory)
{
    private readonly FlashPolicyServer? _policyServer = settings.FlashPolicyPort is { } policyPort
        ? new FlashPolicyServer(settings.Address, policyPort, loggerFactory.CreateLogger<FlashPolicyServer>())
        : null;

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_policyServer is not null)
        {
            await _policyServer.StartAsync(cancellationToken);
        }
        else
        {
            logger.LogWarning("Flash policy server disabled - the game port still answers policy requests as a fallback");
        }

        await base.StartAsync(cancellationToken);

        logger.LogInformation(
            "Game server started on {Address}:{Port} with {HandlerCount} packet handlers",
            settings.Address,
            settings.Port,
            registry.RegisteredCodes.Count);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        if (_policyServer is not null)
        {
            await _policyServer.StopAsync(cancellationToken);
        }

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
        new GameClientDataProcessor(LoggerFactory.CreateLogger<GameClientDataProcessor>(), TransportBufferSize, registry);
}
