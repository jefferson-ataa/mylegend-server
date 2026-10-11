using Game.Server.Packets;

namespace Game.Server.Players;

// Narrow on purpose: a world entity should be constructible without a socket, and should be able
// to outlive a dropped connection.
public interface IPlayerSession
{
    Task SendAsync<TMessage>(Opcode opcode, TMessage message, int clientId = 0);
}
