using com.road.yishi.proto.player;
using Game.Server.Packets;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class LoginRequestHandlerTests
{
    private static LoginRequestHandler CreateHandler() => new(NullLogger<LoginRequestHandler>.Instance);

    [Fact]
    public async Task TakesThePlayerIdFromTheHeaderAndNotFromTheMessageBody()
    {
        var message = new LoginReqMsg
        {
            PlayerId = 999,
            Key = "03164f53fd73b80cfcda975c50767150",
            Ekeys = [15, 37, 184, 242, 135, 141, 131, 131],
        };
        var client = FakeClientFactory.Create();
        var header = TestPacketHeader.For(Opcode.LoginGateway, clientId: 287);

        Assert.Null(client.Player);

        await CreateHandler().HandleAsync(client, header, message);

        Assert.True(client.IsConnected);
        Assert.NotNull(client.Player);
        Assert.Equal(287, client.Player.PlayerId);
        Assert.Equal("03164f53fd73b80cfcda975c50767150", client.Player.LoginKey);
    }

    [Theory]
    [InlineData(new int[0])]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7 })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, 256 })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, -1 })]
    public async Task DisconnectsWhenTheEkeysCannotBecomeAKey(int[] ekeys)
    {
        var message = new LoginReqMsg { Key = "03164f53fd73b80cfcda975c50767150", Ekeys = ekeys };
        var client = FakeClientFactory.Create();

        await CreateHandler().HandleAsync(client, TestPacketHeader.For(Opcode.LoginGateway, clientId: 287), message);

        Assert.False(client.IsConnected);
        Assert.Null(client.Player);
    }
}
