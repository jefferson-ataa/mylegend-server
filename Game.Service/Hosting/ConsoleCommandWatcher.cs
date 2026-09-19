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

                // .NET does not treat U+FEFF as whitespace, so Trim() alone leaves a BOM
                // from redirected UTF-8 input attached to the first command.
                var command = line.Trim('﻿').Trim();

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
