using com.road.yishi.proto.campaign;
using com.road.yishi.proto.gameplot;
using com.road.yishi.proto.player;
using com.road.yishi.proto.room;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class CampaignScriptHandlersTests
{
    [Fact]
    public async Task TheDialogNodeRunsOneStepPerRequestAndThenStaysQuiet()
    {
        var (player, session) = OnFirstTrainingMap();

        await ArriveAsync(player, 1000110);
        Assert.Equal([Opcode.Plot], Drain(session));

        await CallbackAsync(player, 3130, 1000110);
        Assert.Equal([Opcode.MoveCamera, Opcode.PlayerMovie, Opcode.Plot], Drain(session));

        await CallbackAsync(player, 3130, 1000110);
        Assert.Equal([Opcode.PlayerMove, Opcode.CampaignNodeUpdate], Drain(session));

        await ArriveAsync(player, 1000110);
        await CallbackAsync(player, 3130, 1000110);
        Assert.Empty(session.Sent);
    }

    [Fact]
    public async Task ARepeatedArrivalDoesNotRepeatTheDialog()
    {
        var (player, session) = OnFirstTrainingMap();

        await ArriveAsync(player, 1000106);
        await ArriveAsync(player, 1000106);

        Assert.Single(session.Sent);
    }

    [Fact]
    public async Task ThePlayerLinesOfADialogCarryThePlayersHeroAndName()
    {
        var (player, session) = OnFirstTrainingMap();

        await ArriveAsync(player, 1000110);
        await CallbackAsync(player, 3130, 1000110);

        var plot = Assert.IsType<PlotMsg>(session.Sent.Last().Message);
        var hero = plot.Infoes.Single(info => info.Text == "Pare!");
        var end = plot.Infoes.Last();

        Assert.Equal((false, 3), (plot.Loop, plot.SceneType));
        Assert.Equal((2, "Novato"), (hero.RoleId, hero.RoleName));
        Assert.Equal(("SESSION_OVER", "mapId:3130|nodeId:1000110|command:2", ""), (end.Event, end.Param, end.RoleName));
        Assert.Contains(plot.Infoes, info => info is { RoleId: 20, RoleName: "Furbolg Demônio" });
    }

    [Fact]
    public async Task TheFlickerAndTheNodeStateUseTheNodeInstanceAndTheTeleportMovesTheArmy()
    {
        var (player, session) = OnFirstTrainingMap();

        await ArriveAsync(player, 1000110);
        await CallbackAsync(player, 3130, 1000110);

        var flicker = Assert.IsType<PlayerMovieMsg>(session.Sent.ElementAt(2).Message);
        Assert.Equal((27658, "FLICKER", 10), (flicker.TargetId, flicker.MovieType, flicker.Delay));

        Drain(session);
        await CallbackAsync(player, 3130, 1000110);

        var move = Assert.IsType<PlayerMoveMsg>(session.Sent.First().Message);
        var node = Assert.IsType<CampaignNodeUpdateMsg>(session.Sent.Last().Message);

        Assert.Equal((player.PlayerId, 10001, 70, 20, false), (move.UserId, move.MapId, move.TarX, move.TarY, move.IsmoveCamera));
        Assert.Equal((27662, 8), (node.NodeId, node.NodeState));
        Assert.Equal((70, 20), (player.Campaign.PosX, player.Campaign.PosY));
    }

    [Fact]
    public async Task TheEscortFollowsTheArmyFromWhereItStands()
    {
        var (player, session) = OnFirstTrainingMap();

        await ArriveAsync(player, 1000106);
        await CallbackAsync(player, 3130, 1000106);
        player.Campaign.MoveTo(69, 19);
        Drain(session);

        await CallbackAsync(player, 10001, 1000106);

        Assert.Equal([Opcode.CampaignNodeUpdate, Opcode.NpcFollow, Opcode.NpcMove], session.Sent.Select(sent => sent.Opcode));

        var follow = Assert.IsType<NPCFollowMsg>(session.Sent.ElementAt(1).Message);
        Assert.Equal((27659, player.PlayerId, 69, 19), (follow.EscortId, follow.FollowId, follow.curposX, follow.curposY));
    }

    [Fact]
    public async Task ThePortalTakesTheArmyAndItsEscortToTheSecondMap()
    {
        var (player, session) = OnFirstTrainingMap();

        await ArriveAsync(player, 1000108);

        Assert.Equal(
            [Opcode.PlayerNodeState, Opcode.RoomCreated, Opcode.CampaignNodeList, Opcode.NpcFollow, Opcode.RoomEnter, Opcode.CampaignArmy],
            session.Sent.Select(sent => sent.Opcode));

        var left = Assert.IsType<PlayerNodeStateMsg>(session.Sent.ElementAt(0).Message);
        var room = Assert.IsType<RoomCreatedMsg>(session.Sent.ElementAt(1).Message);
        var follow = Assert.IsType<NPCFollowMsg>(session.Sent.ElementAt(3).Message);

        Assert.Equal((10001, 1000108, true, player.PlayerId), (left.MapId, left.NodeId, left.IsStand, left.ArmyId));
        Assert.Equal((3, 10002), (room.CreatedType, room.Room.campaignId));
        Assert.Equal((27659, 71, 69), (follow.EscortId, follow.curposX, follow.curposY));
        Assert.Equal((10002, 70, 68), (player.Campaign.MapId, player.Campaign.PosX, player.Campaign.PosY));

        Drain(session);
        await ArriveAsync(player, 1000205);

        Assert.Equal([Opcode.Plot], Drain(session));
    }

    [Fact]
    public async Task TheLastNodeOfTheTrainingEndsTheCampaign()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Campaign.Enter(10002, 22, 8);

        await ArriveAsync(player, 1000206);

        Assert.Equal(
            [Opcode.CampaignBuffer, Opcode.ArmySerial, Opcode.ArmySerial, Opcode.MapUpdated, Opcode.CampaignFinish],
            session.Sent.Select(sent => sent.Opcode));

        var buffer = Assert.IsType<CampaignBufferMsg>(session.Sent.First().Message);

        Assert.Equal(player.PlayerId, buffer.ArmyId);
        Assert.False(buffer.ShouldSerializeProperty1());
        Assert.Empty(TestPackets.Serialize(Assert.IsType<EmptyMessage>(session.Sent.Last().Message)));
        Assert.False(player.Campaign.IsOn(10002));

        await ArriveAsync(player, 1000206);
        Assert.Equal(5, session.Sent.Count);
    }

    [Theory]
    [InlineData(3131, 1000110)]
    [InlineData(3130, 1000103)]
    public async Task IgnoresACallbackNoStepIsWaitingFor(int script, int node)
    {
        var (player, session) = OnFirstTrainingMap();

        await ArriveAsync(player, 1000110);
        Drain(session);
        await CallbackAsync(player, script, node);

        Assert.Empty(session.Sent);
    }

    [Fact]
    public async Task IgnoresANodeOfAnotherMapAndAPlayerOutsideACampaign()
    {
        var (player, session) = OnFirstTrainingMap();
        await ArriveAsync(player, 1000205);

        var outside = TestPlayers.Novato(new RecordingSession());
        await ArriveAsync(outside, 1000110);

        Assert.Empty(session.Sent);
        Assert.Empty(((RecordingSession)outside.Session!).Sent);
    }

    [Fact]
    public async Task EnteringTheMapAgainStartsTheScriptsOver()
    {
        var (player, session) = OnFirstTrainingMap();

        await ArriveAsync(player, 1000110);
        player.Campaign.Enter(10001, 24, 66);
        Drain(session);
        await ArriveAsync(player, 1000110);

        Assert.Equal([Opcode.Plot], Drain(session));
    }

    private static (GamePlayer Player, RecordingSession Session) OnFirstTrainingMap()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Campaign.Enter(10001, 24, 66);

        return (player, session);
    }

    private static Opcode[] Drain(RecordingSession session)
    {
        var opcodes = session.Sent.Select(sent => sent.Opcode).ToArray();
        session.Sent.Clear();

        return opcodes;
    }

    private static CampaignScriptPackets Packets() => TestCampaignNodes.ScriptPackets();

    private static async Task ArriveAsync(GamePlayer player, int campDataId)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new CampaignArriveHandler(TestCampaignNodes.Scripts, Packets(), NullLogger<CampaignArriveHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = campDataId, ParaBool1 = true });
    }

    private static async Task CallbackAsync(GamePlayer player, int script, int campDataId)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new CampaignCallbackHandler(TestCampaignNodes.Scripts, Packets(), NullLogger<CampaignCallbackHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignCallback), new CallBackReqMsg { MapId = script, NodeId = campDataId, Cmd = 2 });
    }
}
