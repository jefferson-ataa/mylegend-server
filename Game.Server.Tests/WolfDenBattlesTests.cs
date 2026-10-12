using com.road.yishi.proto.battle;
using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.Server.Tests;

public class WolfDenBattlesTests
{
    [Fact]
    public async Task ANearbyWolfChasesTheHeroWhereHeStandsLikeTheCapture()
    {
        var player = new GamePlayer(7911);
        var session = new RecordingSession();
        player.Bind(session);
        player.Campaign.Enter(1011, 31, 83);

        await LockAsync(player, 101102, locked: true);
        await LockAsync(player, 101102, locked: false);
        await LockAsync(player, 999999, locked: true);

        var (opcode, message) = Assert.Single(session.Sent);

        Assert.Equal(Opcode.NpcChase, opcode);
        Assert.Equal("08B3D80110E73D201F2853", Serialize(message!));
    }

    [Theory]
    [InlineData(101102, 27699, 2)]
    [InlineData(101103, 27700, 2)]
    [InlineData(101105, 27702, 2)]
    [InlineData(101106, 27703, 2)]
    [InlineData(101109, 27706, 3)]
    public async Task EachWolfOpensItsCapturedBattleWithTheArmyAndIsDestroyedAfterTheVictory(int campDataId, int nodeId, int wolves)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        player.Pawns.Recruit(101, 10101, 900, 1);
        player.Pawns.PutInArmy(101, 162);
        player.Campaign.Enter(1011, 18, 86);
        var gp = player.Profile.Gp;

        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        await TestCampaignNodes.ArriveHandler()
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = campDataId, ParaBool1 = true });

        var prepare = Assert.IsType<BattlePrepareMsg>(session.Sent.Single(sent => sent.Opcode == Opcode.BattlePrepare).Message);

        Assert.Equal((6, 1011), (prepare.BattleType, prepare.MapTempId));
        Assert.Equal(Enumerable.Repeat(2011, wolves), prepare.Soldiers.Where(soldier => soldier.Side == 2).Select(soldier => soldier.TempId));
        Assert.Equal([(1, 3, 262), (2, 9, 261)], prepare.Soldiers.Where(soldier => soldier.Side == 1).Select(soldier => (soldier.LivingId, soldier.Pos, soldier.Hp)));

        session.Sent.Clear();
        await TestCampaignNodes.Runner().FinishAsync(player, player.Battle.Current!, CancellationToken.None);

        var destroyed = session.Sent.Select(sent => sent.Message).OfType<CampaignNodeUpdateMsg>().Single();

        Assert.Equal((nodeId, 8, 2113), (destroyed.NodeId, destroyed.NodeState, destroyed.sonType));
        Assert.Equal(gp + 35, player.Profile.Gp);
        Assert.True(player.Campaign.IsOn(1011));
    }

    [Fact]
    public async Task TheWolfDenArmiesAreTheCapturedWolfSoldier()
    {
        var player = new GamePlayer(7911);
        var session = new RecordingSession();
        player.Bind(session);
        player.Campaign.Enter(1011, 18, 86);
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new CampaignSystemArmyHandler(TestCampaignNodes.Scripts, NullLogger<CampaignSystemArmyHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignSystemArmyReq), new CampaignReqMsg { ParaInt1 = 1011 });

        Assert.Equal("10DB0F", Serialize(Assert.Single(session.Sent).Message!));
    }

    [Fact]
    public async Task TheTravellersBagGivesItsGoldOnceLikeTheCapture()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, gold: 1000);
        player.Campaign.Enter(1011, 57, 82);
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await TestCampaignNodes.ArriveHandler()
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = 101108, ParaBool1 = true });
        var gold = player.Castle.Gold;
        await TestCampaignNodes.ArriveHandler()
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = 101108, ParaBool1 = true });

        var sent = session.Sent.ToList();

        Assert.Equal([Opcode.CastleUpdate, Opcode.CampaignNotify, Opcode.CampaignNodeUpdate, Opcode.ChatChannel], sent.Select(packet => packet.Opcode));
        Assert.Equal("0802121243414D504149474E5F4D41505F5343454E45180122104F627469646F3A20353030206F75726F2800", Serialize(sent[1].Message!));
        Assert.Equal("08B9D801100838F403", Serialize(sent[2].Message!));
        Assert.Equal("08031A104F627469646F3A20353030206F75726F", Serialize(sent[3].Message!));
        Assert.InRange(gold, 1500, 1600);
        Assert.Equal(gold, player.Castle.Gold);
    }

    [Fact]
    public async Task BeatingTheFiveWolvesCompletesTheCampaignWithTheCapturedReportAndTheFinishLeavesIt()
    {
        var clock = new ManualClock(new DateTimeOffset(2026, 10, 11, 23, 0, 15, TimeSpan.Zero));
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        player.Pawns.Recruit(101, 10101, 900, 1);
        player.Pawns.PutInArmy(101, 162);
        TestQuests.Accept(player, new PlayerQuests.Quest(70, 0, 0, 0, 0, 0, DateTime.UtcNow));
        player.Campaign.Enter(1011, 18, 86, 1001, clock.GetUtcNow());
        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        var runner = TestCampaignNodes.Runner(clock);

        foreach (var wolf in new[] { 101102, 101103, 101105, 101106, 101109 })
        {
            Assert.DoesNotContain(session.Sent, sent => sent.Opcode == Opcode.CampaignReport);
            await TestCampaignNodes.ArriveHandler()
                .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = wolf, ParaBool1 = true });
            clock.Advance(TimeSpan.FromSeconds(111) / 5);
            await runner.FinishAsync(player, player.Battle.Current!, CancellationToken.None);
        }

        var sent = session.Sent.ToList();
        var report = sent.FindIndex(packet => packet.Opcode == Opcode.CampaignReport);

        Assert.Equal("086F10C604180020002801300538054004480050005800600068007000" + "78F604800100", Serialize(sent[report].Message!));
        Assert.Equal(
            [Opcode.PlayerInfo, Opcode.CampaignReport, Opcode.CampaignRank, Opcode.ChatChannel, Opcode.CampaignCards, Opcode.QuestUpdated, Opcode.CampaignBuffer, Opcode.ArmySerial, Opcode.ArmySerial, Opcode.MapUpdated],
            sent.Skip(report - 1).Take(10).Select(packet => packet.Opcode));
        Assert.Equal("0A1953494E474C455F43414D504149474E5F4D41505F5343454E45100518052000", Serialize(sent[report + 3].Message!));
        Assert.True(player.Campaign.CardsOffered);
        Assert.Equal(4, player.CampaignRanks.All[1001]);

        var rank = Assert.Single(Assert.IsType<com.road.yishi.proto.campaign.RankListRspMsg>(sent[report + 1].Message).RankInfoes);

        Assert.Equal((1, 1001, 4), (rank.UserId, rank.CampaignId, rank.Rank));
        Assert.Equal(1, player.Quests.Find(70)!.Condition1);
        Assert.True(player.Campaign.Completed);

        session.Sent.Clear();
        await new CampaignFinishHandler(NullLogger<CampaignFinishHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignFinishReq), new CampaignReqMsg { ParaInt1 = 1 });

        Assert.Equal(Opcode.CampaignFinish, Assert.Single(session.Sent).Opcode);
        Assert.Equal(0, player.Campaign.MapId);
    }

    [Fact]
    public async Task AnUnfinishedCampaignCannotBeFinished()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        player.Campaign.Enter(1011, 18, 86, 1001);
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new CampaignFinishHandler(NullLogger<CampaignFinishHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignFinishReq), new CampaignReqMsg { ParaInt1 = 1 });

        Assert.Empty(session.Sent);
        Assert.Equal(1011, player.Campaign.MapId);
    }

    [Fact]
    public async Task WithoutGainsTheWolfGivesNoExperienceAndTheBagNoGold()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, gold: 1000);
        player.Pawns.Recruit(101, 10101, 900, 1);
        player.Pawns.PutInArmy(101, 162);
        player.Campaign.Enter(1011, 18, 86, 1001, withoutGains: true);
        var (gp, gold) = (player.Profile.Gp, player.Castle.Gold);
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await TestCampaignNodes.ArriveHandler()
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = 101102, ParaBool1 = true });
        await TestCampaignNodes.Runner().FinishAsync(player, player.Battle.Current!, CancellationToken.None);
        session.Sent.Clear();
        await TestCampaignNodes.ArriveHandler()
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = 101108, ParaBool1 = true });

        var bag = Assert.IsType<CampaignNodeUpdateMsg>(Assert.Single(session.Sent).Message);

        Assert.Equal((27705, 8, 0), (bag.NodeId, bag.NodeState, bag.Param1));
        Assert.Equal(gp, player.Profile.Gp);
        Assert.InRange(player.Castle.Gold, gold, gold + 100);
    }

    private static ValueTask LockAsync(GamePlayer player, int campDataId, bool locked)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return new CampaignNodeLockHandler(TestCampaignNodes.Default, NullLogger<CampaignNodeLockHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.NodeLock), new NodeLockReqMsg { NodeId = campDataId, Lock = locked });
    }

    private static string Serialize(object message)
    {
        using var stream = new MemoryStream();
        Serializer.NonGeneric.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }
}
