using System.Net;
using com.road.yishi.proto.player;
using Game.Database.Templates;
using Game.Database.Users;
using Game.Server.Enums;
using Game.Server.Infrastructure;
using Game.Server.Logic.Creation;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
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
            database,
            TimeProvider.System,
            TestServices.CreateWorld(services),
            new PlayerCreator(database, new TemplateCatalog(), TimeProvider.System, NullLogger<PlayerCreator>.Instance),
            TestRules.Default,
            new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(TimeProvider.System), TestTemplates.Catalog(), TimeProvider.System),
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
