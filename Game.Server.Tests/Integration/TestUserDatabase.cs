using System.Net;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Database.Users;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Logic.Creation;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Fake;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Quests;
using Game.Server.Storage;
using Game.Server.Tests.TestSupport;
using Game.Server.World;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests.Integration;

internal sealed class TestUserDatabase : IAsyncDisposable
{
    public const string ConnectionStringVariable = "TEST_SQLSERVER_CONNECTION_STRING";

    private TestUserDatabase(ServiceProvider services) => Services = services;

    public ServiceProvider Services { get; }

    public PlayerLoadPipeline Loads => Services.GetRequiredService<PlayerLoadPipeline>();

    public PlayerSavePipeline Saves => Services.GetRequiredService<PlayerSavePipeline>();

    public GameServer Server => Services.GetRequiredService<GameServer>();

    public static async Task<TestUserDatabase> CreateAsync()
    {
        var connectionString = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(ConnectionStringVariable))
        {
            InitialCatalog = $"Db_Wartune_User_Test_{Guid.NewGuid():N}",
        }.ConnectionString;

        var services = new ServiceCollection()
            .AddLogging()
            .AddDbContext<UserDbContext>(options => options.UseSqlServer(connectionString))
            .AddSingleton(TimeProvider.System)
            .AddSingleton(new Random(0))
            .AddSingleton(StarterTemplates())
            .AddSingleton(TestRules.Default)
            .AddSingleton(TestCampaignNodes.Default)
            .AddSingleton(TestCampaignNodes.Scripts)
            .AddSingleton(OuterCityLands.LoadDefault())
            .AddSingleton<PlayerLoadPipeline>()
            .AddSingleton<PlayerSavePipeline>()
            .AddScoped<PlayerCreator>()
            .AddScoped<BuildingCreator>()
            .AddScoped<ItemCreator>()
            .AddSingleton(new ServerSettings(IPAddress.Loopback, 0, 4096, 4, null))
            .AddSingleton(new FakeModeSettings(false))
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
            .AddSingleton<LoginPackets>()
            .AddSingleton<WorldManager>()
            .AddSingleton<PacketHandlerRegistry>()
            .AddSingleton<GameServer>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        await using (var scope = services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<UserDbContext>().Database.MigrateAsync();
        }

        return new TestUserDatabase(services);
    }

    public async Task<int> CreatePlayerAsync(string nickName, bool newAccount = false)
    {
        await using var scope = Services.CreateAsyncScope();

        var kit = newAccount ? TestRules.Default.NewAccountKit : TestRules.Default.StarterKit;
        var result = await scope.ServiceProvider.GetRequiredService<PlayerCreator>().CreateAsync(nickName.ToLowerInvariant(), nickName, kit, CancellationToken.None);

        return result.Succeeded ? result.PlayerId : throw new InvalidOperationException($"Could not create {nickName}: {result.Failure}");
    }

    public async Task<TResult> WithDatabaseAsync<TResult>(Func<UserDbContext, Task<TResult>> action)
    {
        await using var scope = Services.CreateAsyncScope();

        return await action(scope.ServiceProvider.GetRequiredService<UserDbContext>());
    }

    public async Task CompleteAsync(int playerId)
    {
        await using var scope = Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<PlayerCreator>().CompleteAsync(playerId, TestRules.Default.NewAccountKit, CancellationToken.None);
    }

    public Task<bool> AuthenticateAsync(int playerId, string? key) =>
        WithDatabaseAsync(db => LoginRequestHandler.ConsumeLoginSessionAsync(db, playerId, key, DateTime.UtcNow, CancellationToken.None));

    public async ValueTask DisposeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<UserDbContext>().Database.EnsureDeletedAsync();
        }

        await Services.DisposeAsync();
    }

    private static TemplateCatalog StarterTemplates()
    {
        using var context = new TemplateDbContext(new DbContextOptionsBuilder<TemplateDbContext>()
            .UseSqlServer("Server=model-only;Database=model-only;")
            .Options);

        var buildings = TestRules.Default.StarterKit.Buildings.Value
            .Select((building, index) => (object)new BuildingTempInfo { RowNumber = index + 1, TemplateId = building.TemplateId })
            .ToList();

        var catalog = new TemplateCatalog();
        catalog.Load(context.Model, TemplateTables.All.ToDictionary(
            table => table.EntityType,
            table => table.EntityType == typeof(BuildingTempInfo) ? buildings
                : table.EntityType == typeof(MapInfo) ? [.. TestTemplates.Maps]
                : table.EntityType == typeof(CampaignInfo) ? [.. TestTemplates.Campaigns]
                : table.EntityType == typeof(PawnTempInfo) ? [.. TestTemplates.Pawns]
                : table.EntityType == typeof(GameHeroTempInfo) ? [.. TestTemplates.Heroes]
                : table.EntityType == typeof(ItemTempInfo) ? [.. TestTemplates.Items]
                : table.EntityType == typeof(LeedTempInfo) ? [.. TestTemplates.Leeds]
                : table.EntityType == typeof(LeedDropInfo) ? [.. TestTemplates.LeedDrops]
                : table.EntityType == typeof(ConfigInfo) ? [.. TestTemplates.Configs]
                : (IReadOnlyList<object>)[]));

        return catalog;
    }
}
