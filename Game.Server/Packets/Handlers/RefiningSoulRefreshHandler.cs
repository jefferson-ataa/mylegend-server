using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.RefiningSoulRefresh)]
public sealed class RefiningSoulRefreshHandler(ILogger<RefiningSoulRefreshHandler> logger) : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        logger.LogDebug("Player {PlayerId} asked for the soul refining, which the server does not answer yet", player.PlayerId);

        return ValueTask.CompletedTask;
    }
}
