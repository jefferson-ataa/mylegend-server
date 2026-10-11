using Game.Network.Protocol;

namespace Game.Server.Packets.Dispatch;

public abstract class PacketHandler<TMessage> : IPacketHandler<TMessage>
{
    public abstract ValueTask HandleAsync(GameClient client, PacketHeader header, TMessage message);
}
