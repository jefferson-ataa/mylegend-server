using Game.Network.Protocol;

namespace Game.Server.Packets.Dispatch;

public abstract class PacketHandler<TMessage> : IPacketHandler<TMessage>
{
    public abstract void Handle(GameClient client, in PacketHeader header, TMessage message);
}
