namespace Game.Server.Packets;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PacketAttribute(ushort code) : Attribute
{
    public ushort Code { get; } = code;
}
