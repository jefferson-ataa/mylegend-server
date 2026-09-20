using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Server.Packets;
using Game.Server.Packets.Dispatch;

namespace Game.Server.Tests.Fixtures;

internal sealed class FixtureMessageA;

internal sealed class FixtureMessageB;

[Packet(Opcode.LoginReqMsg)]
internal sealed class RealHandlerForFakeOverride : PacketHandler<LoginReqMsg>
{
    internal static bool WasCalled { get; set; }

    public override void Handle(GameClient client, in PacketHeader header, LoginReqMsg message) => WasCalled = true;
}

[FakePacket(Opcode.LoginReqMsg)]
internal sealed class FakeHandlerOverridingReal : PacketHandler<LoginReqMsg>
{
    internal static bool WasCalled { get; set; }

    public override void Handle(GameClient client, in PacketHeader header, LoginReqMsg message) => WasCalled = true;
}

[FakePacket((Opcode)9004)]
internal sealed class DuplicateFakeHandlerA : PacketHandler<FixtureMessageA>
{
    public override void Handle(GameClient client, in PacketHeader header, FixtureMessageA message)
    {
    }
}

[FakePacket((Opcode)9004)]
internal sealed class DuplicateFakeHandlerB : PacketHandler<FixtureMessageA>
{
    public override void Handle(GameClient client, in PacketHeader header, FixtureMessageA message)
    {
    }
}

[Packet((Opcode)9001)]
internal sealed class DuplicateHandlerA : PacketHandler<FixtureMessageA>
{
    public override void Handle(GameClient client, in PacketHeader header, FixtureMessageA message)
    {
    }
}

[Packet((Opcode)9001)]
internal sealed class DuplicateHandlerB : PacketHandler<FixtureMessageA>
{
    public override void Handle(GameClient client, in PacketHeader header, FixtureMessageA message)
    {
    }
}

[Packet((Opcode)9002)]
internal sealed class HandlerWithoutInterface
{
}

[Packet((Opcode)9003)]
internal sealed class HandlerWithTwoInterfaces : IPacketHandler<FixtureMessageA>, IPacketHandler<FixtureMessageB>
{
    public void Handle(GameClient client, in PacketHeader header, FixtureMessageA message)
    {
    }

    public void Handle(GameClient client, in PacketHeader header, FixtureMessageB message)
    {
    }
}
