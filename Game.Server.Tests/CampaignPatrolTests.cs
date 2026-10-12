using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Tests.TestSupport;
using ProtoBuf;

namespace Game.Server.Tests;

public class CampaignPatrolTests
{
    [Fact]
    public void TheFirstTickMovesEveryWolfToTheFirstPointTheCaptureShows()
    {
        var (player, session) = OnWolfDen();

        TestCampaignNodes.Patrol().Tick(player, 1011);

        Assert.Equal(
            [(27699, 49, 73), (27700, 63, 73), (27702, 37, 58), (27703, 27, 29), (27706, 52, 36)],
            Moves(session));
        Assert.Contains("08B7D801201B281D", session.Sent.Select(sent => Serialize(sent.Message!)));
    }

    [Fact]
    public void AWolfGoesBackAndForthAlongItsPoints()
    {
        var (player, session) = OnWolfDen();
        var patrol = TestCampaignNodes.Patrol();

        for (var tick = 0; tick < 6; tick++)
        {
            patrol.Tick(player, 1011);
        }

        Assert.Equal(
            [(63, 73), (73, 66), (63, 67), (73, 66), (63, 73), (73, 66)],
            Moves(session).Where(move => move.NodeId == 27700).Select(move => (move.X, move.Y)));
        Assert.Equal(
            [(27, 29), (33, 33), (27, 29), (33, 33), (27, 29), (33, 33)],
            Moves(session).Where(move => move.NodeId == 27703).Select(move => (move.X, move.Y)));
    }

    [Fact]
    public void DestroyedWolvesAndTheWolfInTheBattleStayPut()
    {
        var (player, session) = OnWolfDen();
        player.Campaign.Destroy(101102, 73, 0);
        player.Battle.Start(1011, 101103, TestCampaignNodes.Scripts.Find(1011, 101103)!.Steps[0].Actions[0], []);

        TestCampaignNodes.Patrol().Tick(player, 1011);

        Assert.Equal([27702, 27703, 27706], Moves(session).Select(move => move.NodeId));
    }

    [Fact]
    public void LeavingTheCampaignStopsThePatrol()
    {
        var (player, _) = OnWolfDen();
        var patrol = player.Campaign.StartPatrol();

        player.Campaign.Leave();

        Assert.True(patrol.IsCancellationRequested);
    }

    private static (GamePlayer Player, RecordingSession Session) OnWolfDen()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        player.Campaign.Enter(1011, 18, 86, 1001);

        return (player, session);
    }

    private static List<(int NodeId, int X, int Y)> Moves(RecordingSession session) =>
        session.Sent.Where(sent => sent.Opcode == Opcode.NpcMove)
            .Select(sent => (NPCMoveMsg)sent.Message!)
            .Select(move => (move.Id, move.CurPosX, move.CurPosY))
            .ToList();

    private static string Serialize(object message)
    {
        using var stream = new MemoryStream();
        Serializer.NonGeneric.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }
}
