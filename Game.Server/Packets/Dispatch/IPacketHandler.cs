using Game.Network.Clients;

namespace Game.Server.Packets.Dispatch;

public interface IPacketHandler<TMessage>
{
    void Handle(BaseClient client, TMessage message);
}
