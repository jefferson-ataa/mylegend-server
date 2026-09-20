using com.road.yishi.proto.player;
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
        var handler = new LoginRequestHandler();

        handler.Handle(client, message);
    }
}
