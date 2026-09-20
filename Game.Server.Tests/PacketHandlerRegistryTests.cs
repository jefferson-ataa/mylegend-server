using com.road.yishi.proto.player;
using Game.Server.Packets;
using Game.Server.Packets.Dispatch;
using Game.Server.Tests.Fixtures;
using Game.Server.Tests.TestSupport;
using ProtoBuf;

namespace Game.Server.Tests;

public class PacketHandlerRegistryTests
{
    [Fact]
    public void DispatchesTheLoginRequestOpcode()
    {
        var body = Serialize(new LoginReqMsg
        {
            Key = "03164f53fd73b80cfcda975c50767150",
            Ekeys = [15, 37, 184, 242, 135, 141, 131, 131],
        });
        var client = FakeClientFactory.Create();

        var dispatched = PacketHandlerRegistry.TryDispatch(client, TestPacketHeader.For(Opcode.LoginReqMsg), body);

        Assert.True(dispatched);
    }

    [Fact]
    public void ReturnsFalseForAnUnknownOpcode()
    {
        var client = FakeClientFactory.Create();

        var dispatched = PacketHandlerRegistry.TryDispatch(client, TestPacketHeader.Create(65000), ReadOnlySpan<byte>.Empty);

        Assert.False(dispatched);
    }

    [Fact]
    public void ThrowsWhenTwoHandlersClaimTheSameOpcode()
    {
        var candidates = new[] { typeof(DuplicateHandlerA), typeof(DuplicateHandlerB) };

        var exception = Assert.Throws<InvalidOperationException>(() => PacketHandlerRegistry.Build(candidates, fakeModeEnabled: false));

        Assert.Contains("9001", exception.Message);
    }

    [Fact]
    public void ThrowsWhenAHandlerDoesNotImplementIPacketHandler()
    {
        var candidates = new[] { typeof(HandlerWithoutInterface) };

        Assert.Throws<InvalidOperationException>(() => PacketHandlerRegistry.Build(candidates, fakeModeEnabled: false));
    }

    [Fact]
    public void ThrowsWhenAHandlerImplementsIPacketHandlerMoreThanOnce()
    {
        var candidates = new[] { typeof(HandlerWithTwoInterfaces) };

        Assert.Throws<InvalidOperationException>(() => PacketHandlerRegistry.Build(candidates, fakeModeEnabled: false));
    }

    [Fact]
    public void FakeModeDisabledKeepsOnlyTheRealHandlerRegistered()
    {
        RealHandlerForFakeOverride.WasCalled = false;
        FakeHandlerOverridingReal.WasCalled = false;

        var candidates = new[] { typeof(RealHandlerForFakeOverride), typeof(FakeHandlerOverridingReal) };

        var dispatchers = PacketHandlerRegistry.Build(candidates, fakeModeEnabled: false);

        Assert.True(dispatchers.TryGetValue((ushort)Opcode.LoginReqMsg, out var dispatcher));

        var client = FakeClientFactory.Create();
        dispatcher(client, TestPacketHeader.For(Opcode.LoginReqMsg), Serialize(new LoginReqMsg()));

        Assert.True(RealHandlerForFakeOverride.WasCalled);
        Assert.False(FakeHandlerOverridingReal.WasCalled);
    }

    [Fact]
    public void FakeModeEnabledOverridesTheRealHandlerForTheSameOpcode()
    {
        RealHandlerForFakeOverride.WasCalled = false;
        FakeHandlerOverridingReal.WasCalled = false;

        var candidates = new[] { typeof(RealHandlerForFakeOverride), typeof(FakeHandlerOverridingReal) };

        var dispatchers = PacketHandlerRegistry.Build(candidates, fakeModeEnabled: true);
        var client = FakeClientFactory.Create();

        dispatchers[(ushort)Opcode.LoginReqMsg](client, TestPacketHeader.For(Opcode.LoginReqMsg), Serialize(new LoginReqMsg()));

        Assert.False(RealHandlerForFakeOverride.WasCalled);
        Assert.True(FakeHandlerOverridingReal.WasCalled);
    }

    [Fact]
    public void ThrowsWhenTwoFakeHandlersClaimTheSameOpcode()
    {
        var candidates = new[] { typeof(DuplicateFakeHandlerA), typeof(DuplicateFakeHandlerB) };

        var exception = Assert.Throws<InvalidOperationException>(
            () => PacketHandlerRegistry.Build(candidates, fakeModeEnabled: true));

        Assert.Contains("9004", exception.Message);
    }

    private static byte[] Serialize<T>(T message)
    {
        using var stream = new MemoryStream();

        Serializer.Serialize(stream, message);

        return stream.ToArray();
    }
}
