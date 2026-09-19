using Game.Server;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace Game.Service.Hosting;

internal static class GameServerRunner
{
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(30);

    internal static async Task<int> RunAsync()
    {
        await using var provider = ServiceRegistry.BuildProvider();
        using var shutdown = new ShutdownSignal();

        var gameServer = provider.GetRequiredService<GameServer>();
        await gameServer.StartAsync(shutdown.Token);

        Log.Information("Server is running, type /stop to shut down gracefully");

        _ = Task.Run(() => new ConsoleCommandWatcher(shutdown).WatchAsync());

        await shutdown.WaitAsync();

        Log.Information("Shutting down the game server");

        using var stopTimeout = new CancellationTokenSource(StopTimeout);
        await gameServer.StopAsync(stopTimeout.Token);

        return 0;
    }
}
