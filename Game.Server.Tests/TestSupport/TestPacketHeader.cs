using Game.Network.Protocol;
using Game.Server.Packets;

namespace Game.Server.Tests.TestSupport;

// Length/checksum are left at defaults: framing already happened by the time a handler runs.
internal static class TestPacketHeader
{
    internal static PacketHeader For(Opcode opcode, int clientId = 0) => Create((ushort)opcode, clientId);

    internal static PacketHeader Create(ushort code, int clientId = 0) =>
        new(PacketHeader.ExpectedMagic, PacketHeader.Size, Checksum: 0, code, clientId, Extend1: 0, Extend2: 0);
}
