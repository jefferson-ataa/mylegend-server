using Game.Server.Enums;

namespace Game.Server.Packets.Dispatch;

// Deliberately a different type from PacketAttribute, not a bool flag on it: a handler marked with
// this is never even instantiated unless fake mode is on (see PacketHandlerRegistry.Build), and a
// class's attribute tells you that at a glance - no need to read a parameter value.
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class FakePacketAttribute(Opcode code) : Attribute
{
    public ushort Code { get; } = (ushort)code;
}
