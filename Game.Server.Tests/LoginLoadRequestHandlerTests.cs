using com.road.yishi.proto.campaign;
using System.Net;
using com.road.yishi.proto.army;
using com.road.yishi.proto.player;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class LoginLoadRequestHandlerTests
{
    private static readonly PlayerDataMsg InitRequest = new() { Castle = true, Build = true, Friend = true };
    private static readonly PlayerDataMsg LoginOverRequest = new() { Quest = true, Shop = true, Active = true };

    [Fact]
    public async Task TheFirstRequestSendsTheInitDataAndTheLoginOverRequestSendsTheLoginState()
    {
        var session = new RecordingSession();
        var client = FakeClientFactory.Create();
        client.Player = TestPlayers.Heroi(session);

        await Handle(client, InitRequest);

        Assert.Equal(12, session.Sent.Count);
        Assert.Equal(Opcode.CastleLands, session.Sent.Last().Opcode);
        Assert.DoesNotContain(session.Sent, sent => sent.Opcode == Opcode.PlayerLoginState);

        await Handle(client, LoginOverRequest);

        Assert.Equal([Opcode.QuestUpdated, Opcode.PlayerLoginState, Opcode.CampaignRank], session.Sent.Skip(12).Select(sent => sent.Opcode));
    }

    [Fact]
    public async Task TheLoginOverRequestTellsTheCampaignsAlreadyCompletedSoTheNextOnesOpen()
    {
        var session = new RecordingSession();
        var client = FakeClientFactory.Create();
        client.Player = TestPlayers.Heroi(session);
        client.Player.CampaignRanks.Record(1002, 3);
        client.Player.CampaignRanks.Record(1001, 4);

        await Handle(client, InitRequest);
        await Handle(client, LoginOverRequest);

        var ranks = Assert.IsType<RankListRspMsg>(session.Sent.Last().Message);

        Assert.Equal(Opcode.CampaignRank, session.Sent.Last().Opcode);
        Assert.Equal([(1, 1001, 4), (1, 1002, 3)], ranks.RankInfoes.Select(rank => (rank.UserId, rank.CampaignId, rank.Rank)));
    }

    [Fact]
    public async Task TheInitRequestWithTheArmyFlagAlsoSendsTheArmyAndTheCastleTroops()
    {
        var session = new RecordingSession();
        var client = FakeClientFactory.Create();
        client.Player = TestPlayers.Heroi(session);

        await Handle(client, new PlayerDataMsg { Castle = true, Army = true });

        Assert.Equal([Opcode.ArmySerial, Opcode.ArmyPawnUpdated], session.Sent.Skip(12).Select(sent => sent.Opcode));
        Assert.Equal([10101], Assert.IsType<ArmyPawnUpdatedMsg>(session.Sent.Last().Message).ArmyPawns.Select(pawn => pawn.TempateId));
    }

    [Fact]
    public async Task TheInitRequestWithTheBagFlagSendsTheBagAfterTheCastleTroops()
    {
        var session = new RecordingSession();
        var client = FakeClientFactory.Create();
        client.Player = TestPlayers.Heroi(session, items:
        [
            new PlayerItems.Item(1, 1012002, 1, 0, 0, 1, true, 70202),
            new PlayerItems.Item(2, 1042002, 4, 1, 2, 1, true, 70402),
        ]);

        await Handle(client, new PlayerDataMsg { Castle = true, Army = true, Bag = true });

        Assert.Equal(
            [Opcode.ArmySerial, Opcode.ArmyPawnUpdated, Opcode.ItemMoved, Opcode.ItemMoved],
            session.Sent.Skip(12).Select(sent => sent.Opcode));
    }

    [Fact]
    public async Task AnEmptyBagSendsNoBagPacket()
    {
        var session = new RecordingSession();
        var client = FakeClientFactory.Create();
        client.Player = TestPlayers.Heroi(session);

        await Handle(client, new PlayerDataMsg { Castle = true, Bag = true });

        Assert.DoesNotContain(session.Sent, sent => sent.Opcode == Opcode.ItemMoved);
    }

    [Fact]
    public async Task RepeatedRequestsSendNothingMore()
    {
        var session = new RecordingSession();
        var client = FakeClientFactory.Create();
        client.Player = TestPlayers.Heroi(session);

        await Handle(client, InitRequest);
        await Handle(client, LoginOverRequest);
        await Handle(client, InitRequest);
        await Handle(client, LoginOverRequest);
        await Handle(client, new PlayerDataMsg { User = true });

        Assert.Equal(15, session.Sent.Count);
    }

    [Fact]
    public async Task TheLoginStateWaitsForTheInitData()
    {
        var session = new RecordingSession();
        var client = FakeClientFactory.Create();
        client.Player = TestPlayers.Heroi(session);

        await Handle(client, LoginOverRequest);

        Assert.Empty(session.Sent);
    }

    [Fact]
    public async Task ARequestBeforeLoginIsIgnored()
    {
        var client = FakeClientFactory.Create();

        await Handle(client, InitRequest);

        Assert.True(client.IsConnected);
        Assert.Null(client.Player);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task OfflineGoldIsKeptOrDroppedAtLoginAccordingToTheRules(bool accruesOffline, bool restarted)
    {
        var lastSeen = DateTime.UtcNow.AddHours(-1);
        var client = FakeClientFactory.Create();
        client.Player = TestPlayers.Heroi(new RecordingSession(), goldAccruedAt: lastSeen);

        await Handle(client, InitRequest, TestRules.With(accruesOffline: accruesOffline));

        Assert.Equal(restarted, client.Player.Castle.GoldAccruedAt > lastSeen);
    }

    private static ValueTask Handle(Game.Server.Network.GameClient client, PlayerDataMsg message, GameRules? rules = null) =>
        new LoginLoadRequestHandler(
                TestServices.OfflineBuildingCreator(),
                rules ?? TestRules.Default,
                TimeProvider.System,
                new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(TimeProvider.System), TestTemplates.Catalog(), TimeProvider.System),
                new QuestPackets(TimeProvider.System),
                new ArmyPackets(TestTemplates.Catalog(), rules ?? TestRules.Default),
                new ItemPackets(rules ?? TestRules.Default),
                TestDailyGuide.Packets(),
                OuterCityLands.LoadDefault(),
                TestTemplates.Catalog(),
                NullLogger<LoginLoadRequestHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.LoginLoadReq, clientId: 1), message);
}
