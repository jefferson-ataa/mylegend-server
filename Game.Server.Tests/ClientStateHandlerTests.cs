using System.Net;
using com.road.yishi.proto.player;
using Game.Server.Infrastructure;
using Game.Server.Packets;
using Game.Server.Packets.Handlers;
using Game.Server.Players.BuildQueue;
using Game.Server.Players.Login;
using Game.Server.Players.Profile;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class ClientStateHandlerTests
{
    [Fact]
    public async Task StoresTheSceneTheClientEnteredAndMarksTheProfileDirty()
    {
        var client = FakeClientFactory.Create();
        client.Player = TestPlayers.Heroi(new RecordingSession());

        await Handle(client, (int)ClientState.OuterCity);

        Assert.Equal((int)ClientState.OuterCity, client.Player.Profile.LoginState);
        Assert.True(client.Player.Profile.IsDirty);
    }

    [Fact]
    public async Task IgnoresAnUnknownState()
    {
        var client = FakeClientFactory.Create();
        client.Player = TestPlayers.Heroi(new RecordingSession());

        await Handle(client, 99);

        Assert.Equal(0, client.Player.Profile.LoginState);
        Assert.False(client.Player.Profile.IsDirty);
    }

    [Theory]
    [InlineData(ClientState.Castle, ClientState.Castle)]
    [InlineData(ClientState.OuterCity, ClientState.OuterCity)]
    [InlineData(ClientState.PvpRoom, ClientState.PvpRoom)]
    [InlineData(ClientState.CampaignMap, ClientState.Castle)]
    [InlineData(ClientState.Battle, ClientState.Castle)]
    public void TheNextLoginOnlyRestoresScenesTheServerCanResume(ClientState stored, ClientState sent)
    {
        var session = new RecordingSession();
        var packets = new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(TimeProvider.System), TimeProvider.System);

        packets.SendLoginState(TestPlayers.Heroi(session, loginState: (int)stored));

        var (opcode, message) = Assert.Single(session.Sent);
        Assert.Equal(Opcode.PlayerLoginState, opcode);
        Assert.Equal((int)sent, Assert.IsType<LoginStateMsg>(message).State);
    }

    private static ValueTask Handle(Game.Server.Network.GameClient client, int state) =>
        new ClientStateHandler(NullLogger<ClientStateHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.PlayerClientState), new LoginStateMsg { State = state });
}
