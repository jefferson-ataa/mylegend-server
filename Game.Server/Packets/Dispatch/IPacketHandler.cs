using Game.Network.Protocol;

namespace Game.Server.Packets.Dispatch;

public interface IPacketHandler<TMessage>
{
    void Handle(GameClient client, in PacketHeader header, TMessage message);
}
