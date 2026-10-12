using System.Net;
using Game.Database.Users;
using Game.Server.Logic;
using Game.Server.Infrastructure;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Fake;
using Game.Server.Storage;
using Game.Server.Tests.Fixtures;
using Game.Server.World;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests.TestSupport;

internal static class TestServices
{
    internal static ServiceProvider Create() =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton<FixtureDependency>()
            .AddSingleton<StorageLog>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

    internal static PacketHandlerRegistry CreateRegistry(IServiceProvider? services = null, bool fakeModeEnabled = false) =>
        new((services ?? Create()).GetRequiredService<IServiceScopeFactory>(), new FakeModeSettings(fakeModeEnabled));

    internal static PacketHandlerRegistry CreateRegistry(IServiceProvider services, IEnumerable<Type> candidateTypes, bool fakeModeEnabled = false) =>
        new(services.GetRequiredService<IServiceScopeFactory>(), candidateTypes, fakeModeEnabled);

    internal static BuildingCreator OfflineBuildingCreator() =>
        new(
            new UserDbContext(new DbContextOptionsBuilder<UserDbContext>().UseSqlServer("Server=never-opened;Database=never-opened;").Options),
            TestTemplates.Catalog(),
            TestRules.Default,
            TimeProvider.System,
            NullLogger<BuildingCreator>.Instance);

    internal static ItemCreator OfflineItemCreator() =>
        new(
            new UserDbContext(new DbContextOptionsBuilder<UserDbContext>().UseSqlServer("Server=never-opened;Database=never-opened;").Options),
            TestRules.Default,
            new Random(0),
            NullLogger<ItemCreator>.Instance);

    internal static WorldManager CreateWorld(
        IServiceProvider services,
        IEnumerable<Type>? storageTypes = null,
        ServerSettings? settings = null,
        TimeProvider? clock = null)
    {
        var scopeFactory = services.GetRequiredService<IServiceScopeFactory>();
        var types = (storageTypes ?? typeof(WorldManager).Assembly.GetTypes()).ToArray();
        var loads = new PlayerLoadPipeline(scopeFactory, NullLogger<PlayerLoadPipeline>.Instance, types);
        var saves = new PlayerSavePipeline(scopeFactory, loads, NullLogger<PlayerSavePipeline>.Instance, types);

        return new WorldManager(loads, saves, settings ?? new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), clock ?? TimeProvider.System, NullLogger<WorldManager>.Instance);
    }
}
