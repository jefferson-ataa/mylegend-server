using Game.Server.Packets;

namespace Game.Server.World;

public sealed class GamePlayer(IPlayerSession session)
{
    public int PlayerId { get; init; }

    public string NickName { get; init; } = "";

    /// <summary>MD5(tempPassword) sent by the client - Docs/04-handshake-login.md.</summary>
    public string LoginKey { get; init; } = "";

    // The client stamps its own id into every header it sends (SocketManager.as:81), so the
    // server answering with anything else would be inconsistent - callers never pass it.
    public Task SendAsync<TMessage>(Opcode opcode, TMessage message) =>
        session.SendAsync(opcode, message, PlayerId);
}
