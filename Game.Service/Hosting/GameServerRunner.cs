using Game.Database.Configuration;
using Game.Server.Network;
using Game.Server.Packets.Fake;
using Game.Server.World;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace Game.Service.Hosting;

internal static class GameServerRunner
{
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(30);

    internal static async Task<int> RunAsync()
    {
        await using var provider = ServiceRegistry.BuildProvider();

        if (!provider.GetRequiredService<FakeModeSettings>().Enabled
            && provider.GetRequiredService<DatabaseSettings>().UserConnectionString is null)
        {
            Log.Fatal(
                "{Variable} is required unless FAKE_MODE=true; the .env is read from {Directory}",
                DatabaseSettings.UserConnectionStringVariable,
                Directory.GetCurrentDirectory());

            return 1;
        }

        using var shutdown = new ShutdownSignal();

        await TemplateCatalogStartup.LoadAsync(provider, shutdown.Token);

        var gameServer = provider.GetRequiredService<GameServer>();
        await gameServer.StartAsync(shutdown.Token);

        var saveScheduler = provider.GetRequiredService<PlayerSaveScheduler>();
        saveScheduler.Start();

        Log.Information("Server is running, type /stop to shut down gracefully");

        _ = Task.Run(() => new ConsoleCommandWatcher(shutdown).WatchAsync());

        await shutdown.WaitAsync();

        Log.Information("Shutting down the game server");

        await saveScheduler.StopAsync();

        using var stopTimeout = new CancellationTokenSource(StopTimeout);

        try
        {
            await gameServer.StopAsync(stopTimeout.Token);
        }
        catch (OperationCanceledException) when (stopTimeout.IsCancellationRequested)
        {
            Log.Warning("Connections did not finish within {StopTimeout}, exiting anyway", StopTimeout);
        }

        return 0;
    }
}
