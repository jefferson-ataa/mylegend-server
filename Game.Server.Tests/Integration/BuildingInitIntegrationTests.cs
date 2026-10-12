using com.road.yishi.proto.army;
using com.road.yishi.proto.building;
using Game.Database.Users;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests.Integration;

public class BuildingInitIntegrationTests
{
    [SqlServerFact]
    public async Task AnEmptyCastleGetsTheTownHallTheResidenceTheBarracksAndTheFirstQueue()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        await database.WithDatabaseAsync(db => db.Buildings.ExecuteDeleteAsync());
        await database.WithDatabaseAsync(db => db.BuildOrders.ExecuteDeleteAsync());

        var session = new RecordingSession();
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        player.Bind(session);

        await InitAsync(database, player);

        var buildings = Assert.IsType<BuildingInfoListMsg>(session.Sent.Single(sent => sent.Opcode == Opcode.BuildingInfoList).Message);
        var queue = Assert.IsType<BuildOrderList>(session.Sent.Single(sent => sent.Opcode == Opcode.BuildingOrderSend).Message);

        Assert.Equal([90101, 120101, 40201], buildings.Buildings.Select(building => building.TemplateId));
        Assert.Equal(
            [Opcode.ArmyPawnUpdated, Opcode.BuildingInfoList],
            session.Sent.Where(sent => sent.Opcode is Opcode.ArmyPawnUpdated or Opcode.BuildingInfoList).Select(sent => sent.Opcode));
        Assert.Equal([10101], Assert.IsType<ArmyPawnUpdatedMsg>(session.Sent.Single(sent => sent.Opcode == Opcode.ArmyPawnUpdated).Message).ArmyPawns.Select(pawn => pawn.TempateId));
        Assert.Equal((1, (int)BuildOrderType.Building, 0), (queue.BuildOrders.Single().OrderId, queue.BuildOrders.Single().OrderType, queue.BuildOrders.Single().RemainTime));

        var reloaded = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        Assert.Equal([40201, 90101, 120101], reloaded.Buildings.All.Select(building => building.TemplateId).Order());
        Assert.Single(reloaded.BuildQueue.All);
    }

    [SqlServerFact]
    public async Task ACastleThatAlreadyHasThemGetsNothing()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");

        var session = new RecordingSession();
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        player.Bind(session);

        await InitAsync(database, player);

        Assert.Empty(session.Sent);
        Assert.Equal(3, player.Buildings.All.Count);
    }

    private static async Task InitAsync(TestUserDatabase database, GamePlayer player)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<UserDbContext>();
        var templates = TestTemplates.Catalog();
        var handler = new BuildingInitHandler(
            context,
            new BuildingCreator(context, templates, TestRules.Default, TimeProvider.System, NullLogger<BuildingCreator>.Instance),
            new BuildQueuePackets(TimeProvider.System),
            new ArmyPackets(templates, TestRules.Default),
            TestRules.Default,
            TimeProvider.System);
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await handler.HandleAsync(client, TestPacketHeader.For(Opcode.BuildingInit), new EmptyMessage());
    }
}
