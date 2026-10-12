using com.road.yishi.proto.building;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class BuildQueuePacketsTests
{
    [Fact]
    public void EveryQueueAddedDuringPlayIsAnnouncedWithA104()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        var known = player.BuildQueue.All.Count;

        player.BuildQueue.Add(new PlayerBuildQueue.Order(20, 2, (int)BuildOrderType.Technology, DateTime.UtcNow, 0));
        player.BuildQueue.Add(new PlayerBuildQueue.Order(21, 3, (int)BuildOrderType.Alchemy, DateTime.UtcNow, 0));
        BuildQueuePackets.SendAddedSince(player, known);

        var added = session.Sent.Select(sent => (sent.Opcode, Assert.IsType<OrderInfoMsg>(sent.Message))).ToList();

        Assert.Equal([Opcode.BuildOrderAdded, Opcode.BuildOrderAdded], added.Select(sent => sent.Opcode));
        Assert.Equal(["080210021800", "080310031800"], added.Select(sent => Convert.ToHexString(TestPackets.Serialize(sent.Item2))));
    }
}
