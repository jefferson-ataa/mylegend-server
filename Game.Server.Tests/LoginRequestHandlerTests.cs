using com.road.yishi.proto.player;
using Game.Server.Packets;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class LoginRequestHandlerTests
{
    [Fact]
    public void HandlesTheDocumentedLoginRequestExampleWithoutThrowing()
    {
        // Same key/ekeys as the worked example in Docs/04-handshake-login.md.
        var message = new LoginReqMsg
        {
            Key = "03164f53fd73b80cfcda975c50767150",
            Ekeys = [15, 37, 184, 242, 135, 141, 131, 131],
        };
        var client = FakeClientFactory.Create();
        var header = TestPacketHeader.For(Opcode.LoginReqMsg, clientId: 97);

        new LoginRequestHandler().Handle(client, header, message);
    }

    [Fact]
    public void TakesThePlayerIdFromTheHeaderAndNotFromTheMessageBody()
    {
        // The real client never fills LoginReqMsg.player_id (SocketSendManager.as:60); the account
        // id arrives in the header. The body carries a conflicting value here on purpose.
        var message = new LoginReqMsg
        {
            PlayerId = 999,
            Key = "03164f53fd73b80cfcda975c50767150",
            Ekeys = [15, 37, 184, 242, 135, 141, 131, 131],
        };
        var client = FakeClientFactory.Create();
        var header = TestPacketHeader.For(Opcode.LoginReqMsg, clientId: 287);

        Assert.Null(client.Player);

        new LoginRequestHandler().Handle(client, header, message);

        Assert.NotNull(client.Player);
        Assert.Equal(287, client.Player.PlayerId);
        Assert.Equal("03164f53fd73b80cfcda975c50767150", client.Player.LoginKey);
    }
}
