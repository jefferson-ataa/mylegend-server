using Microsoft.Extensions.Logging;

namespace Game.Server;

public sealed class GameServer(ILogger<GameServer> logger)
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        logger.LogInformation("Game server started");

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Game server stopped");

        return Task.CompletedTask;
    }
}
