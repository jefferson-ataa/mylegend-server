using com.road.yishi.proto.battle;
using com.road.yishi.proto.quest;
using com.road.yishi.proto.worldmap;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using MapUpdatedMsg = com.road.yishi.proto.army.MapUpdatedMsg;

namespace Game.Server.Tests;

public class OuterCityAttackTests
{
    [Fact]
    public async Task TheArmyWalksWhereTheClientSentIt()
    {
        var player = TestPlayers.Heroi(new RecordingSession());

        await MoveAsync(player, player.Castle.MapId, (480, 880), (720, 720));

        Assert.Equal((36, 36), player.OuterCityArmy.Position);
        Assert.Equal((36, 36), new ArmyPackets(TestTemplates.Catalog(), TestRules.Default).OuterCityPosition(player));
    }

    [Fact]
    public async Task AMoveOnAnotherMapIsIgnored()
    {
        var player = TestPlayers.Heroi(new RecordingSession());

        await MoveAsync(player, 100000099, (720, 720));

        Assert.Null(player.OuterCityArmy.Position);
    }

    [Fact]
    public async Task AttackingAMineOpensItsBattleWithTheArmySplitInTwo()
    {
        var session = new RecordingSession();
        var player = WithArmy(session, 151);

        await AttackAsync(player, 16, 34);

        Assert.Equal([Opcode.MapUpdated, Opcode.MapUpdated, Opcode.MapUpdated, Opcode.BattlePrepare], session.Sent.Select(sent => sent.Opcode));

        var land = Assert.IsType<MapUpdatedMsg>(session.Sent.ElementAt(2).Message).WildLand;
        var prepare = Assert.IsType<BattlePrepareMsg>(session.Sent.Last().Message);

        Assert.Equal((853876, 4, player.PlayerId), (land.Id, land.State, land.CurArmyIds.Single()));
        Assert.Equal((1, 100), (prepare.BattleType, prepare.MapTempId));
        Assert.Equal(
            [(1, 10101, 1, 3, 244), (2, 10101, 1, 9, 243), (4, 6504, 2, 5, 175)],
            prepare.Soldiers.Select(soldier => (soldier.LivingId, soldier.TempId, soldier.Side, soldier.Pos, soldier.Hp)));
        Assert.Equal((3, 10101), (prepare.Heros.Single().LivingId, prepare.Heros.Single().PawnTempId));
        Assert.Equal(853876, player.Battle.Current!.LandId);
    }

    [Fact]
    public async Task WinningTheMineBattleBringsTheArmyBackToRest()
    {
        var session = new RecordingSession();
        var player = WithArmy(session, 150);
        await AttackAsync(player, 36, 34);
        var fight = player.Battle.Current!;
        session.Sent.Clear();

        await TestCampaignNodes.Runner().FinishAsync(player, fight, CancellationToken.None);

        Assert.Equal(
            [Opcode.BattleOver, Opcode.ArmySerial, Opcode.BattleReport, Opcode.MapUpdated, Opcode.MapUpdated, Opcode.LeedUpdated, Opcode.ChatChannel, Opcode.CastleUpdate, Opcode.CastleLands, Opcode.MapUpdated],
            session.Sent.Select(sent => sent.Opcode));
        Assert.Equal(4, Assert.IsType<BattleReportMsg>(session.Sent.ElementAt(2).Message).BattleScene);

        var land = Assert.IsType<MapUpdatedMsg>(session.Sent.Last(sent => sent.Opcode == Opcode.MapUpdated).Message).WildLand;

        Assert.Equal((853877, player.PlayerId, "Heroi", 1), (land.Id, land.OccupyPlayerId, land.OccupyPlayerName, land.State));
        Assert.True(player.Lands.Has(853877));
    }

    [Fact]
    public async Task OccupyingAMineCountsForQuest60()
    {
        var session = new RecordingSession();
        var player = WithArmy(session, 150);
        TestQuests.Accept(player, new PlayerQuests.Quest(60, 0, 0, 0, 0, 0, DateTime.UtcNow));
        await AttackAsync(player, 16, 34);
        var fight = player.Battle.Current!;
        session.Sent.Clear();

        await TestCampaignNodes.Runner().FinishAsync(player, fight, CancellationToken.None);

        var quest = Assert.Single(Assert.IsType<QuestUpdatedRspMsg>(session.Sent.Single(sent => sent.Opcode == Opcode.QuestUpdated).Message).Quests);
        Assert.Equal((60, 1), (quest.TemplateId, quest.Condition1));
    }

    [Theory]
    [InlineData(100000099, 16, 34)]
    [InlineData(0, 71, 54)]
    [InlineData(0, 1, 1)]
    public async Task RefusesAnotherMapAMineWithoutACapturedBattleOrAnEmptySpot(int mapId, int posX, int posY)
    {
        var session = new RecordingSession();
        var player = WithArmy(session, 150);

        await AttackAsync(player, posX, posY, mapId == 0 ? player.Castle.MapId : mapId);

        Assert.Empty(session.Sent);
        Assert.Null(player.Battle.Current);
    }

    private static GamePlayer WithArmy(RecordingSession session, int soldiers)
    {
        var player = TestPlayers.Heroi(session);
        player.LoginDataSent = true;
        player.Pawns.Recruit(101, 10101, 900, 1);
        player.Pawns.PutInArmy(101, soldiers);

        return player;
    }

    private static async Task MoveAsync(GamePlayer player, int mapId, params (int X, int Y)[] steps)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        var message = new PosMoveMsg { MapId = mapId, ArmyId = player.PlayerId };
        message.Routes.AddRange(steps.Select(step => new RouteMsg { X = step.X, Y = step.Y }));

        await new OuterCityMoveHandler(NullLogger<OuterCityMoveHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.OuterCityMove), message);
    }

    private static async Task AttackAsync(GamePlayer player, int posX, int posY, int? mapId = null)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        var army = new ArmyPackets(TestTemplates.Catalog(), TestRules.Default);

        await new OuterCityAttackHandler(
                OuterCityLands.LoadDefault(),
                army,
                new BattlePackets(army, TestTemplates.Catalog(), TestRules.Default, TestCampaignNodes.Settings),
                TimeProvider.System,
                NullLogger<OuterCityAttackHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.OuterCityAttack), new MapPhysicAttackMsg { MapId = mapId ?? player.Castle.MapId, PosX = posX, PosY = posY });
    }
}
