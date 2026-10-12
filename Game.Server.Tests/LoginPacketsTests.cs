using System.Net;
using System.Reflection;
using com.road.yishi.proto.army;
using com.road.yishi.proto.building;
using com.road.yishi.proto.player;
using Game.Server.Enums;
using Game.Server.Infrastructure;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using ProtoBuf;

namespace Game.Server.Tests;

public class LoginPacketsTests
{
    private static readonly DateTime OpenedAt = new(2026, 9, 21, 4, 16, 21);

    private static readonly Opcode[] CountedByTheClient =
    [
        Opcode.LoadCastle,
        Opcode.LoadBuild,
        Opcode.LoadBuildOrder,
        Opcode.LoadFriendList,
        Opcode.LoadWater,
        Opcode.SendSysProperty,
        Opcode.PlayerAasRefresh,
        Opcode.ChallengeTime,
        Opcode.SendVersion,
        Opcode.SnsReq,
    ];

    [Fact]
    public void PlayerInfoCarriesTheProfileAndMarksEveryFieldPresent()
    {
        var player = TestPlayers.Heroi(new RecordingSession());

        var message = Packets().PlayerInfo(player);

        Assert.Equal((1, "Heroi", 7, 25500, 2), (message.PlayerId, message.NickName, message.Grades, message.NoviceProcess, message.Job));
        Assert.Equal(255, message.QuestSiteLen);
        Assert.Equal(player.Profile.QuestSite, message.QuestSite);
        Assert.Equal("S-Test", message.ServerName);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}$", message.signDate);
        Assert.Equal(1, message.Order.PlayerId);
        Assert.Empty(MissingFields(message));
        Assert.Empty(MissingFields(message.Order));
    }

    [Fact]
    public void PlayerInfoSurvivesARoundTripWithEveryField()
    {
        var message = Packets().PlayerInfo(TestPlayers.Heroi(new RecordingSession()));

        using var stream = new MemoryStream();
        Serializer.Serialize(stream, message);
        stream.Position = 0;

        Assert.Empty(MissingFields(Serializer.Deserialize<PlayerMsg>(stream)));
    }

    [Fact]
    public void InitDataFollowsTheOrderOfTheOriginalServerAndCoversEveryCountedPacket()
    {
        var session = new RecordingSession();

        Packets().SendInitData(TestPlayers.Heroi(session));

        var opcodes = session.Sent.Select(sent => sent.Opcode).ToArray();

        Assert.Equal(
            [
                Opcode.SendVersion,
                Opcode.SendSysProperty,
                Opcode.ChallengeTime,
                Opcode.ChallengeTime,
                Opcode.LoadBuild,
                Opcode.LoadBuildOrder,
                Opcode.LoadCastle,
                Opcode.LoadWater,
                Opcode.LoadFriendList,
                Opcode.SnsReq,
                Opcode.PlayerAasRefresh,
            ],
            opcodes);

        var counted = session.Sent.Where(sent => sent.Message is not ChallengeCoolTimeMsg { Type: 1 }).Select(sent => sent.Opcode);

        Assert.Equal(CountedByTheClient.Order(), counted.Order());
    }

    [Fact]
    public void AFreshAccountGetsTheSameCountedInitWithEmptyBuildingAndOrderLists()
    {
        var session = new RecordingSession();

        Packets().SendInitData(TestPlayers.Novato(session));

        var counted = session.Sent.Where(sent => sent.Message is not ChallengeCoolTimeMsg { Type: 1 }).Select(sent => sent.Opcode);

        Assert.Equal(CountedByTheClient.Order(), counted.Order());
        Assert.Empty(Message<BuildingInfoListMsg>(session, Opcode.LoadBuild).Buildings);
        Assert.Empty(Message<BuildOrderList>(session, Opcode.LoadBuildOrder).BuildOrders);

        var castle = Message<BaseCastleMsg>(session, Opcode.LoadCastle);

        Assert.Equal((100000031, 27, 46), (castle.MapId, castle.PosX, castle.PosY));
    }

    [Fact]
    public void InitDataDescribesTheCastleAndItsBuildingsLikeTheOriginalServer()
    {
        var session = new RecordingSession();

        Packets().SendInitData(TestPlayers.Heroi(session));

        var castle = Message<BaseCastleMsg>(session, Opcode.LoadCastle);

        Assert.Equal((765959, 100000031, 26, 46), (castle.Id, castle.MapId, castle.PosX, castle.PosY));
        Assert.Equal((1, "Heroi", 7, 500), (castle.OccupyPlayerId, castle.OccupyPlayerName, castle.Grade, castle.LeftEnergy));

        var buildings = Message<BuildingInfoListMsg>(session, Opcode.LoadBuild).Buildings;

        Assert.Equal([5271, 5270, 5269], buildings.Select(building => building.BuildingId));
        Assert.Equal([402, 1201, 901], buildings.Select(building => building.SonType));
        Assert.All(buildings, building => Assert.Equal((1, 0, false, ""), (building.UserId, building.CastleId, building.IsExist, building.CreatedDate)));

        var system = Message<SystemPropertyMsg>(session, Opcode.SendSysProperty);

        Assert.Equal("2026-09-21 04:16:21", system.sysstarTime);
    }

    [Fact]
    public void BuildOrdersReportTheTimeStillRemaining()
    {
        var session = new RecordingSession();

        Packets().SendInitData(TestPlayers.Heroi(session, orderBeginUtc: DateTime.UtcNow.AddSeconds(-10), orderNeedTime: 60));

        var order = Assert.Single(Message<BuildOrderList>(session, Opcode.LoadBuildOrder).BuildOrders);

        Assert.InRange(order.RemainTime, 48, 50);
        Assert.Equal(60, order.NeedTime);
    }

    [Fact]
    public void LoginStateCarriesTheStoredState()
    {
        var session = new RecordingSession();

        Packets().SendLoginState(TestPlayers.Heroi(session, loginState: 3));

        var state = Message<LoginStateMsg>(session, Opcode.PlayerLoginState);

        Assert.Equal((1, 3), (state.PlayerId, state.State));
    }

    private static LoginPackets Packets() =>
        new(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null, "S-Test", OpenedAt), new BuildQueuePackets(TimeProvider.System), TestTemplates.Catalog(), TimeProvider.System);

    private static TMessage Message<TMessage>(RecordingSession session, Opcode opcode) =>
        Assert.IsType<TMessage>(session.Sent.First(sent => sent.Opcode == opcode).Message);

    private static IEnumerable<string> MissingFields(object message) =>
        message.GetType()
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(method => method.Name.StartsWith("ShouldSerialize", StringComparison.Ordinal) && method.GetParameters().Length == 0)
            .Where(method => !(bool)method.Invoke(message, null)!)
            .Select(method => method.Name["ShouldSerialize".Length..]);
}
