using Game.Server.Packets;

namespace Game.Server.Players;

public sealed class GamePlayer(IPlayerSession session)
{
    public int PlayerId { get; init; }

    public string NickName { get; init; } = "";

    public string LoginKey { get; init; } = "";

    public bool LoginDataSent { get; set; }

    public Task SendAsync<TMessage>(Opcode opcode, TMessage message) =>
        session.SendAsync(opcode, message, PlayerId);
}
