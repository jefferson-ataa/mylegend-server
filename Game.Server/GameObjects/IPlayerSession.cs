using Game.Server.Packets;

namespace Game.Server.GameObjects;

public interface IPlayerSession
{
    Task SendAsync<TMessage>(Opcode opcode, TMessage message, int clientId = 0);

    void Disconnect();
}
