using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Network;
using Game.Server.Packets;
using Game.Server.Tests.Fixtures;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class GameClientDataProcessorTests
{
    [Fact]
    public async Task AFailingHandlerOrAnUndecodableBodyDoesNotStopTheNextPacket()
    {
        await using var services = TestServices.Create();
        var registry = TestServices.CreateRegistry(
            services,
            [typeof(ThrowingHandler), typeof(HandlerWithDependency), typeof(RealHandlerForFakeOverride)]);
        var processor = new GameClientDataProcessor(NullLogger.Instance, 4096, registry);
        var client = FakeClientFactory.Create();
        var cipher = new StreamCipher();

        byte[] stream =
        [
            .. TestPackets.Encrypt(cipher, 9006, []),
            .. TestPackets.Encrypt(cipher, (ushort)Opcode.LoginGateway, [0xFF, 0xFF, 0xFF]),
            .. TestPackets.Encrypt(cipher, 9005, []),
        ];

        await processor.ProcessAsync(client, stream);

        Assert.True(client.IsConnected);
        Assert.Equal(1, services.GetRequiredService<FixtureDependency>().Calls);
    }

    [Fact]
    public async Task UnhandledCodesAreCountedInTheOrderTheyFirstArrived()
    {
        await using var services = TestServices.Create();
        var registry = TestServices.CreateRegistry(services, [typeof(HandlerWithDependency)]);
        var processor = new GameClientDataProcessor(NullLogger.Instance, 4096, registry);
        var client = FakeClientFactory.Create();
        var cipher = new StreamCipher();

        byte[] stream =
        [
            .. TestPackets.Encrypt(cipher, 8209, []),
            .. TestPackets.Encrypt(cipher, 9005, []),
            .. TestPackets.Encrypt(cipher, 4000, [0x08, 0x01]),
            .. TestPackets.Encrypt(cipher, 8209, []),
        ];

        await processor.ProcessAsync(client, stream);

        Assert.Equal([(8209, 2), (4000, 1)], processor.Unhandled.Snapshot());
        Assert.Equal(1, services.GetRequiredService<FixtureDependency>().Calls);
    }

    [Fact]
    public void TheOpcodeCatalogNamesClientCodesWithTheirOfficialConstants()
    {
        Assert.True(OpcodeCatalog.TryGet(8209, out var invites));
        Assert.Equal("U_C_INVITEINFO_LIST", invites.Name);
        Assert.Null(invites.Message);

        Assert.True(OpcodeCatalog.TryGet((ushort)Opcode.PlayerClientState, out var clientState));
        Assert.Equal("U_PLAYER_CLIENT_STATE", clientState.Name);
        Assert.Equal("LoginStateMsg", clientState.Message);
        Assert.Equal("send", clientState.Direction);
    }
}
