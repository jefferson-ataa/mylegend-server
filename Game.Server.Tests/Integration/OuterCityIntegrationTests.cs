using com.road.yishi.proto.army;
using Game.Database.Users;
using Game.Server.Enums;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests.Integration;

public class OuterCityIntegrationTests
{
    [SqlServerFact]
    public async Task EachPlayerSeesOnlyTheCastlesOfTheirOwnMap()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var neighbourId = await database.CreatePlayerAsync("Vizinho");
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        player.Bind(new RecordingSession());

        var alone = await RequestAsync(database, player, "0_0,0_1");

        Assert.Equal(100000000 + playerId, player.Castle.MapId);
        Assert.Equal([playerId], alone.BaseCastles.Select(castle => castle.OccupyPlayerId));

        await database.WithDatabaseAsync(async db =>
        {
            var castle = await db.Castles.SingleAsync(castle => castle.PlayerId == neighbourId);
            castle.MapId = player.Castle.MapId;
            castle.PosX = 30;
            await db.SaveChangesAsync();
            return 0;
        });

        var near = await RequestAsync(database, player, "0_0,0_1");
        var far = await RequestAsync(database, player, "3_3");

        Assert.Equal("0_0,0_1", near.ReqGrid);
        Assert.Equal([playerId, neighbourId], near.BaseCastles.Select(castle => castle.OccupyPlayerId).Order());
        Assert.Equal("Vizinho", near.BaseCastles.Single(castle => castle.OccupyPlayerId == neighbourId).OccupyPlayerName);
        Assert.Empty(far.BaseCastles);
        Assert.Empty(far.WildLands);
        Assert.Equal([853876, 853877], near.WildLands.Select(land => land.Id).Order());

        var mine = near.WildLands.Single(land => land.Id == 853877);

        Assert.Equal((100, 36, 34, 200410, 20, 10, 1), (mine.MapId, mine.PosX, mine.PosY, mine.TemplateId, mine.Type, mine.Level, mine.State));
        Assert.Equal((43200000, 324, 0), (mine.RefreshTime, mine.FightCapaity, mine.OccupyPlayerId));
        Assert.Equal((6505, 1), (mine.ArmyPawns.Single().TempateId, mine.ArmyPawns.Single().OwnPawns));

        player.Lands.Occupy(853876, DateTime.UtcNow);
        var occupied = (await RequestAsync(database, player, "0_0")).WildLands.Single(land => land.Id == 853876);

        Assert.Equal((playerId, "Heroi"), (occupied.OccupyPlayerId, occupied.OccupyPlayerName));
    }

    private static async Task<PhysicListUpdateMsg> RequestAsync(TestUserDatabase database, Game.Server.GameObjects.GamePlayer player, string screens)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await using var scope = database.Services.CreateAsyncScope();

        await new OuterCityPhysicsHandler(scope.ServiceProvider.GetRequiredService<UserDbContext>(), OuterCityLands.LoadDefault(), TimeProvider.System, NullLogger<OuterCityPhysicsHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.OuterCityPhysics), new PhysicUpdateReqMsg { MapId = player.Castle.MapId, ReqGrid = screens });

        return Assert.IsType<PhysicListUpdateMsg>(((RecordingSession)player.Session!).Sent.Last().Message);
    }
}
