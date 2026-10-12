using Game.Database.Configuration;
using Game.Database.Templates;
using Game.Database.Templates.Import;
using Game.Database.Users;
using Game.Server.Infrastructure;
using Game.Server.GameObjects;
using Game.Server.Logic;
using Game.Server.Logic.Creation;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Fake;
using Game.Server.Packets.Sending;
using Game.Server.Quests;
using Game.Server.Storage;
using Game.Server.World;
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
            .AddSingleton(GameRules.LoadDefault())
            .AddSingleton(CampaignNodes.LoadDefault())
            .AddSingleton(CampaignScripts.LoadDefault())
            .AddSingleton(OuterCityLands.LoadDefault())
            .AddSingleton(TimeProvider.System)
            .AddSingleton(Random.Shared)
            .AddSingleton<TemplateCatalog>()
            .AddSingleton<PacketHandlerRegistry>()
            .AddSingleton<PlayerLoadPipeline>()
            .AddSingleton<PlayerSavePipeline>()
            .AddSingleton<WorldManager>()
            .AddSingleton<PlayerSaveScheduler>()
            .AddSingleton<LoginPackets>()
            .AddSingleton<BuildQueuePackets>()
            .AddSingleton<QuestPackets>()
            .AddSingleton<AlchemyPackets>()
            .AddSingleton<LeedPackets>()
            .AddSingleton<RefiningSoulPackets>()
            .AddSingleton<QuestTracker>()
            .AddSingleton<IPlayerListener>(services => services.GetRequiredService<QuestTracker>())
            .AddSingleton<DailyGuide>()
            .AddSingleton<IPlayerListener>(services => services.GetRequiredService<DailyGuide>())
            .AddSingleton<CampaignScriptPackets>()
            .AddSingleton<CampaignPackets>()
            .AddSingleton<BattlePackets>()
            .AddSingleton<BattleRunner>()
            .AddSingleton<CampaignPatrol>()
            .AddSingleton<PlayerPackets>()
            .AddSingleton<ArmyPackets>()
            .AddSingleton<ItemPackets>()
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

        services.AddSingleton(database);

        if (database.UserConnectionString is { } userConnectionString)
        {
            services.AddDbContext<UserDbContext>(options => options.UseSqlServer(userConnectionString));
            services.AddScoped<PlayerCreator>();
            services.AddScoped<BuildingCreator>();
            services.AddScoped<ItemCreator>();
        }

        if (database.TemplateConnectionString is { } templateConnectionString)
        {
            services.AddDbContext<TemplateDbContext>(options => options.UseSqlServer(templateConnectionString));
            services.AddScoped<TemplateImporter>();
            services.AddScoped<NewbieImporter>();
        }
    }
}
