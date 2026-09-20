using Game.Database.Configuration;
using Game.Database.Contexts;
using Game.Server;
using Game.Server.Infrastructure;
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
                builder.AddSerilog(Log.Logger, dispose: false);
            })
            .AddSingleton(ServerSettings.FromEnvironment())
            .AddSingleton<GameServer>();

        AddDatabase(services);

        return services.BuildServiceProvider();
    }

    // No repository depends on a database yet (see the persistence bootstrap plan) - registering
    // GameDbContext is a no-op if DATABASE_DRIVER was never set, so FAKE_MODE and plain
    // development keep working with zero database configuration. AddDbContext itself never opens
    // a connection either way; that only happens on first query.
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
