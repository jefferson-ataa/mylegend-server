using Serilog;

namespace Game.Service.Hosting;

internal sealed class ConsoleCommandWatcher(ShutdownSignal shutdown)
{
    internal async Task WatchAsync()
    {
        try
        {
            while (!shutdown.Token.IsCancellationRequested)
            {
                var line = await Console.In.ReadLineAsync(shutdown.Token);
                if (line is null)
                {
                    return;
                }

                var command = line.Trim();

                if (string.Equals(command, "/stop", StringComparison.OrdinalIgnoreCase))
                {
                    Log.Information("Shutdown requested via /stop command");
                    shutdown.Request();
                    return;
                }

                Log.Warning("Unknown console command {Command}, available commands: /stop", command);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
