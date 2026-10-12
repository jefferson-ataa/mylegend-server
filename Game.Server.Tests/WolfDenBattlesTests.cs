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
