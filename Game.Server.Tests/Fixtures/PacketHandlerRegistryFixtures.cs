using Game.Network.Clients;
using Game.Server.Packets;

namespace Game.Server.Tests.Fixtures;

internal sealed class FixtureMessageA;

internal sealed class FixtureMessageB;

[Packet((Opcode)9001)]
internal sealed class DuplicateHandlerA : PacketHandler<FixtureMessageA>
{
    public override void Handle(BaseClient client, FixtureMessageA message)
    {
    }
}

[Packet((Opcode)9001)]
internal sealed class DuplicateHandlerB : PacketHandler<FixtureMessageA>
{
    public override void Handle(BaseClient client, FixtureMessageA message)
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
    public void Handle(BaseClient client, FixtureMessageA message)
    {
    }

    public void Handle(BaseClient client, FixtureMessageB message)
    {
    }
}
