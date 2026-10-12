using com.road.yishi.proto.campaign;
using com.road.yishi.proto.room;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class CampaignExitHandlerTests
{
    [Fact]
    public async Task LeavingTheCampaignSendsThePlayerBackHome()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Campaign.Enter(10001, 24, 66);

        await HandleAsync(player);

        var (opcode, message) = Assert.Single(session.Sent);
        var exited = Assert.IsType<CampaignExitMsg>(message);

        Assert.Equal(Opcode.CampaignExited, opcode);
        Assert.Equal((1, player.PlayerId, player.PlayerId), (exited.Result, exited.PlayerId, exited.ArmyId));
        Assert.Equal(TestCampaignNodes.Settings.ServerName, exited.ServerName);
        Assert.False(player.Campaign.IsOn(10001));
    }

    [Fact]
    public async Task OutsideACampaignThereIsNothingToLeave()
    {
        var session = new RecordingSession();

        await HandleAsync(TestPlayers.Novato(session));

        Assert.Empty(session.Sent);
    }

    private static async Task HandleAsync(GamePlayer player)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new CampaignExitHandler(TestCampaignNodes.Settings, NullLogger<CampaignExitHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignExit), new RoomExitMsg { Msg = "" });
    }
}
