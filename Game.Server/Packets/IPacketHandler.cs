using Game.Network.Clients;

namespace Game.Server.Packets;

public interface IPacketHandler<TMessage>
{
    void Handle(BaseClient client, TMessage message);
}
