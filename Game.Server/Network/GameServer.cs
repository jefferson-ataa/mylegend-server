using System.Collections.Concurrent;
using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Policy;
using Game.Network.Processing;
using Game.Network.Server;
using Game.Server.Infrastructure;
using Game.Server.Packets.Dispatch;
using Game.Server.World;
using Microsoft.Extensions.Logging;

namespace Game.Server.Network;

public sealed class GameServer(
    ILogger<GameServer> logger,
    ILoggerFactory loggerFactory,
    ServerSettings settings,
    PacketHandlerRegistry registry,
    WorldManager world)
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

    private readonly ConcurrentDictionary<Guid, Task> _logouts = new();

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
        await Task.WhenAll(_logouts.Values).WaitAsync(cancellationToken);

        var failed = await world.SaveAllAsync(cancellationToken);

        if (failed > 0)
        {
            logger.LogError("{FailedCount} players could not be saved on shutdown", failed);
        }

        if (_policyServer is not null)
        {
            await _policyServer.StopAsync(cancellationToken);
        }

        logger.LogInformation("Game server stopped");
    }

    protected override BaseClient GetNewClient(TcpClient client, ClientDataProcessor processor)
    {
        var gameClient = new GameClient(this, client, TransportBufferSize, LoggerFactory.CreateLogger<GameClient>(), processor);

        gameClient.OnDisconnected += disconnected =>
        {
            (processor as GameClientDataProcessor)?.Unhandled.LogSummary(gameClient);
            TrackLogout(gameClient);
        };

        return gameClient;
    }

    protected override ClientDataProcessor GetNewDataProcessor() =>
        new GameClientDataProcessor(LoggerFactory.CreateLogger<GameClientDataProcessor>(), TransportBufferSize, registry);

    private void TrackLogout(GameClient client)
    {
        var logout = LogoutAsync(client);

        _logouts[client.Id] = logout;
        _ = logout.ContinueWith(_ => _logouts.TryRemove(client.Id, out Task? _), TaskScheduler.Default);
    }

    private async Task LogoutAsync(GameClient client)
    {
        if (client.Player is not { } player)
        {
            return;
        }

        try
        {
            await world.LogoutAsync(player, client, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Logout of player {PlayerId} failed", player.PlayerId);
        }
    }
}
