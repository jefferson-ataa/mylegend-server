using Game.Database.Configuration;
using Game.Database.Contexts;
using Game.Server;
using Game.Server.Infrastructure;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Fake;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace Game.Service.Hosting;

internal static class ServiceRegistry
{
    internal static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection()
            .AddLogging(builder =>
            {
                builder.ClearProviders();
                builder.SetMinimumLevel(LogLevel.Trace);
                builder.AddSerilog(Log.Logger, dispose: false);
            })
            .AddSingleton(ServerSettings.FromEnvironment())
            .AddSingleton(FakeModeSettings.FromEnvironment())
            .AddSingleton<PacketHandlerRegistry>()
            .AddSingleton<GameServer>();

        AddDatabase(services);

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        });
    }

    private static void AddDatabase(IServiceCollection services)
    {
        var database = DatabaseSettings.FromEnvironment();

        if (database is null)
        {
            return;
        }

        switch (database.Driver)
        {
            case DatabaseDriver.SqlServer:
                services.AddDbContext<GameDbContext, SqlServerGameDbContext>(options =>
                    options.UseSqlServer(database.ConnectionString));
                break;

            case DatabaseDriver.MySql:
                services.AddDbContext<GameDbContext, MySqlGameDbContext>(options =>
                    options.UseMySql(database.ConnectionString, MySqlServerVersionPolicy.Default));
                break;

            default:
                throw new InvalidOperationException($"Unhandled database driver {database.Driver}");
        }
    }
}
