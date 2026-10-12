using com.road.yishi.proto.building;
using Game.Database.Users;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests.Integration;

public class BuildingCreationIntegrationTests
{
    [SqlServerFact]
    public async Task APlayerAtLevel18GetsTheDepotTheSeminaryAndTheFirstTechnologyOnce()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        await database.WithDatabaseAsync(db => db.Players.Where(row => row.Id == playerId).ExecuteUpdateAsync(row => row.SetProperty(player => player.Grades, 18)));

        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        await using var scope = database.Services.CreateAsyncScope();
        var creator = Creator(scope);

        var created = await creator.CreateUnlockedByLevelAsync(player, CancellationToken.None);
        var again = await creator.CreateUnlockedByLevelAsync(player, CancellationToken.None);

        Assert.Equal([30101, 50101, 130400], created.Select(building => building.TemplateId));
        Assert.Empty(again);
        Assert.Equal([(1, 1), (2, 2), (3, 3)], player.BuildQueue.All.Select(order => (order.OrderId, order.OrderType)).Order());
        Assert.All(created, building => Assert.True(building.Id > 0));

        var reloaded = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        Assert.Single(reloaded.BuildQueue.All, order => order.OrderType == 2);

        Assert.Equal(
            created.Select(building => (building.Id, building.TemplateId)).Order(),
            reloaded.Buildings.All.Where(building => created.Any(c => c.Id == building.Id)).Select(building => (building.Id, building.TemplateId)).Order());
    }

    [SqlServerFact]
    public async Task UpgradingTheBarracksToLevel2CreatesTheMissingResidenceInTheSame4130()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        await database.WithDatabaseAsync(db => db.Buildings.Where(row => row.TemplateId == 120101).ExecuteDeleteAsync());

        var session = new RecordingSession();
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        player.Bind(session);

        await using var scope = database.Services.CreateAsyncScope();
        var barracks = player.Buildings.All.Single(building => building.SonType == (int)BuildingType.Barracks);
        var handler = new BuildingUpgradeHandler(TestTemplates.Catalog(), TestRules.Default, Creator(scope), TimeProvider.System, NullLogger<BuildingUpgradeHandler>.Instance);
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await handler.HandleAsync(client, TestPacketHeader.For(Opcode.BuildingUpgrade), new BuildingOptionReqMsg { BuildingId = barracks.Id });

        var list = Assert.IsType<BuildingInfoListMsg>(session.Sent.Single(sent => sent.Opcode == Opcode.BuildingInfoList).Message);
        var residence = player.Buildings.All.Single(building => building.SonType == (int)BuildingType.Residence);

        Assert.Equal([(barracks.Id, 40202), (residence.Id, 120101)], list.Buildings.Select(building => (building.BuildingId, building.TemplateId)));
        Assert.True(await database.WithDatabaseAsync(db => db.Buildings.AnyAsync(row => row.Id == residence.Id && row.TemplateId == 120101)));
    }

    private static BuildingCreator Creator(AsyncServiceScope scope) =>
        new(scope.ServiceProvider.GetRequiredService<UserDbContext>(), TestTemplates.Catalog(), TestRules.Default, TimeProvider.System, NullLogger<BuildingCreator>.Instance);
}
