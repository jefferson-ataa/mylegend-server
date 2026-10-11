using System.Net;
using com.road.yishi.proto.player;
using Game.Database.Users;
using Game.Server.Infrastructure;
using Game.Server.Packets;
using Game.Server.Packets.Handlers;
using Game.Server.Players.Authentication;
using Game.Server.Players.BuildQueue;
using Game.Server.Players.Login;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class LoginRequestHandlerTests
{
    [Theory]
    [InlineData(new int[0])]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7 })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, 256 })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, -1 })]
    public async Task DisconnectsBeforeAuthenticatingWhenTheEkeysCannotBecomeAKey(int[] ekeys)
    {
        await using var services = TestServices.Create();
        await using var database = new UserDbContext(new DbContextOptionsBuilder<UserDbContext>()
            .UseSqlServer("Server=never-opened;Database=never-opened;")
            .Options);

        var handler = new LoginRequestHandler(
            new LoginAuthenticator(database, TimeProvider.System),
            TestServices.CreateWorld(services),
            new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(TimeProvider.System), TimeProvider.System),
            NullLogger<LoginRequestHandler>.Instance);
        var client = FakeClientFactory.Create();

        await handler.HandleAsync(
            client,
            TestPacketHeader.For(Opcode.LoginGateway, clientId: 1),
            new LoginReqMsg { Key = "03164f53fd73b80cfcda975c50767150", Ekeys = ekeys });

        Assert.False(client.IsConnected);
        Assert.Null(client.Player);
    }
}
