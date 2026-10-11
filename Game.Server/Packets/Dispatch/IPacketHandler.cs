using Game.Network.Protocol;

namespace Game.Server.Packets.Dispatch;

public interface IPacketHandler<TMessage>
{
    ValueTask HandleAsync(GameClient client, PacketHeader header, TMessage message);
}
