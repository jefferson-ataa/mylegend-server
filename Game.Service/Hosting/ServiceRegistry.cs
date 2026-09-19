using Game.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace Game.Service.Hosting;

internal static class ServiceRegistry
{
    internal static ServiceProvider BuildProvider() =>
        new ServiceCollection()
            .AddLogging(builder =>
            {
                builder.ClearProviders();
                builder.AddSerilog(Log.Logger, dispose: false);
            })
            .AddSingleton<GameServer>()
            .BuildServiceProvider();
}
