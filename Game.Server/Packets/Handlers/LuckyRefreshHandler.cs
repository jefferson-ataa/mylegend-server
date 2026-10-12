using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LuckyRefresh)]
public sealed class LuckyRefreshHandler(ILogger<LuckyRefreshHandler> logger) : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        logger.LogDebug("Player {PlayerId} asked for the alchemy, which the server does not answer yet", player.PlayerId);

        return ValueTask.CompletedTask;
    }
}
