using Game.Network.Protocol;
using Game.Server.Network;

namespace Game.Server.Packets.Dispatch;

public abstract class PacketHandler<TMessage> : IPacketHandler<TMessage>
{
    public abstract ValueTask HandleAsync(GameClient client, PacketHeader header, TMessage message);
}
