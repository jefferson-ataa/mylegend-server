using com.road.yishi.proto.worldmap;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class CampaignMoveHandlerTests
{
    [Fact]
    public async Task KeepsTheLastStepOfTheRouteInTilesWithoutAnswering()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Campaign.Enter(10001, 24, 66);

        await HandleAsync(player, Move(10001, player.PlayerId, (700, 1220), (780, 1200), (800, 1200)));

        Assert.Equal((10001, 40, 60), (player.Campaign.MapId, player.Campaign.PosX, player.Campaign.PosY));
        Assert.Empty(session.Sent);
    }

    [Theory]
    [InlineData(10002, 2)]
    [InlineData(10001, 7911)]
    public async Task IgnoresAnotherMapOrAnotherArmy(int mapId, int armyId)
    {
        var player = TestPlayers.Novato(new RecordingSession());
        player.Campaign.Enter(10001, 24, 66);

        await HandleAsync(player, Move(mapId, armyId, (800, 1200)));

        Assert.Equal((24, 66), (player.Campaign.PosX, player.Campaign.PosY));
    }

    [Fact]
    public async Task IgnoresAMoveOutsideACampaign()
    {
        var player = TestPlayers.Novato(new RecordingSession());

        await HandleAsync(player, Move(10001, player.PlayerId, (800, 1200)));

        Assert.Equal((0, 0, 0), (player.Campaign.MapId, player.Campaign.PosX, player.Campaign.PosY));
    }

    private static PosMoveMsg Move(int mapId, int armyId, params (int X, int Y)[] steps)
    {
        var message = new PosMoveMsg { MapId = mapId, ArmyId = armyId };
        message.Routes.AddRange(steps.Select(step => new RouteMsg { X = step.X, Y = step.Y }));

        return message;
    }

    private static async Task HandleAsync(GamePlayer player, PosMoveMsg message)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new CampaignMoveHandler(NullLogger<CampaignMoveHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignMove), message);
    }
}
