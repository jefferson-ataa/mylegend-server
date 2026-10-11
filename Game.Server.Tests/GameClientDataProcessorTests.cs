using Game.Network.Protocol;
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
}
