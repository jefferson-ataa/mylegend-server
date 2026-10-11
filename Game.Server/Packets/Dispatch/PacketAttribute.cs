using Game.Server.Enums;

namespace Game.Server.Packets.Dispatch;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PacketAttribute(Opcode code) : Attribute
{
    public ushort Code { get; } = (ushort)code;
}
