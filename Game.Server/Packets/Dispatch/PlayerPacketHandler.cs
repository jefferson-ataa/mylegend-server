using Game.Network.Protocol;
using Game.Server.GameObjects;
using Game.Server.Network;

namespace Game.Server.Packets.Dispatch;

public abstract class PlayerPacketHandler<TMessage> : PacketHandler<TMessage>
{
    public sealed override ValueTask HandleAsync(GameClient client, PacketHeader header, TMessage message) =>
        client.Player is { } player ? HandleAsync(client, player, message) : ValueTask.CompletedTask;

    protected abstract ValueTask HandleAsync(GameClient client, GamePlayer player, TMessage message);
}
