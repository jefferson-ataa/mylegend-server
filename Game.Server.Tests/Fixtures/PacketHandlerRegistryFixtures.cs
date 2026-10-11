using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Server.Network;
using Game.Server.Packets;
using Game.Server.Packets.Dispatch;

namespace Game.Server.Tests.Fixtures;

[ProtoBuf.ProtoContract]
internal sealed class FixtureMessageA;

internal sealed class FixtureMessageB;

[Packet(Opcode.LoginGateway)]
internal sealed class RealHandlerForFakeOverride : PacketHandler<LoginReqMsg>
{
    internal static bool WasCalled { get; set; }

    public override ValueTask HandleAsync(GameClient client, PacketHeader header, LoginReqMsg message)
    {
        WasCalled = true;

        return ValueTask.CompletedTask;
    }
}

[FakePacket(Opcode.LoginGateway)]
internal sealed class FakeHandlerOverridingReal : PacketHandler<LoginReqMsg>
{
    internal static bool WasCalled { get; set; }

    public override ValueTask HandleAsync(GameClient client, PacketHeader header, LoginReqMsg message)
    {
        WasCalled = true;

        return ValueTask.CompletedTask;
    }
}

[FakePacket((Opcode)9004)]
internal sealed class DuplicateFakeHandlerA : PacketHandler<FixtureMessageA>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, FixtureMessageA message) => ValueTask.CompletedTask;
}

[FakePacket((Opcode)9004)]
internal sealed class DuplicateFakeHandlerB : PacketHandler<FixtureMessageA>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, FixtureMessageA message) => ValueTask.CompletedTask;
}

[Packet((Opcode)9001)]
internal sealed class DuplicateHandlerA : PacketHandler<FixtureMessageA>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, FixtureMessageA message) => ValueTask.CompletedTask;
}

[Packet((Opcode)9001)]
internal sealed class DuplicateHandlerB : PacketHandler<FixtureMessageA>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, FixtureMessageA message) => ValueTask.CompletedTask;
}

[Packet((Opcode)9002)]
internal sealed class HandlerWithoutInterface
{
}

[Packet((Opcode)9003)]
internal sealed class HandlerWithTwoInterfaces : IPacketHandler<FixtureMessageA>, IPacketHandler<FixtureMessageB>
{
    public ValueTask HandleAsync(GameClient client, PacketHeader header, FixtureMessageA message) => ValueTask.CompletedTask;

    public ValueTask HandleAsync(GameClient client, PacketHeader header, FixtureMessageB message) => ValueTask.CompletedTask;
}

[Packet((Opcode)9005)]
internal sealed class HandlerWithDependency(FixtureDependency dependency) : PacketHandler<FixtureMessageA>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, FixtureMessageA message)
    {
        dependency.Calls++;

        return ValueTask.CompletedTask;
    }
}

internal sealed class FixtureDependency
{
    internal int Calls { get; set; }
}

[Packet((Opcode)9006)]
internal sealed class ThrowingHandler : PacketHandler<FixtureMessageA>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, FixtureMessageA message) =>
        throw new InvalidOperationException("Handler failure on purpose");
}
