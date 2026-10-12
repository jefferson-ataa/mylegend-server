using com.road.yishi.proto.army;
using com.road.yishi.proto.outercity;
using Game.Server.Enums;
using Game.Server.Network;
using Game.Server.Packets;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ArmyUpdatedGridMsg = com.road.yishi.proto.army.ArmyUpdatedGridMsg;

namespace Game.Server.Tests;

public class OuterCityTests
{
    [Fact]
    public void ScreensAreThousandPixelSquaresOfFiftyTiles()
    {
        Assert.Equal([(0, 0), (0, 1), (-1, 0)], OuterCityScreens.Parse("0_0, 0_1,-1_0,bad,1_x,"));
        Assert.Equal((0, 0), OuterCityScreens.Of(26, 46));
        Assert.Equal((1, 0), OuterCityScreens.Of(50, 49));
        Assert.Equal((-1, -1), OuterCityScreens.Of(-1, -1));
    }

    [Fact]
    public async Task TheOwnArmyIsSentWhenItsScreenIsRequested()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);

        await HandleArmiesAsync(player, 100000031, "0_0,1_0");

        var army = Assert.Single(Assert.IsType<ArmyUpdatedGridMsg>(Assert.Single(session.Sent).Message).UpdatedArmies);

        Assert.Equal((2, 2, 100000031, 27, 46), (army.ArmyId, army.PlayerId, army.MapId, army.CurPosX, army.CurPosY));
        Assert.Equal((2, 1, "Novato"), (army.herotempId, army.Grades, army.NickName));
    }

    [Theory]
    [InlineData(100000031, "1_0,1_1")]
    [InlineData(100000032, "0_0")]
    public async Task NothingIsSentForOtherScreensOrAnotherMap(int mapId, string files)
    {
        var session = new RecordingSession();

        await HandleArmiesAsync(TestPlayers.Novato(session), mapId, files);

        Assert.Empty(session.Sent);
    }

    private static async Task HandleArmiesAsync(Game.Server.GameObjects.GamePlayer player, int mapId, string files)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new OuterCityArmiesHandler(NullLogger<OuterCityArmiesHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.OuterCityArmies), new OutercityReqMsg { MapId = mapId, Files = files });
    }
}
