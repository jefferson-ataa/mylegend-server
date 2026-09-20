using Game.Network.Clients;

namespace Game.Server.Packets.Dispatch;

public abstract class PacketHandler<TMessage> : IPacketHandler<TMessage>
{
    public abstract void Handle(BaseClient client, TMessage message);
}
