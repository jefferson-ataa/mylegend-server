using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LuckyRefresh)]
public sealed class LuckyRefreshHandler(GameRules rules, AlchemyPackets packets, ILogger<LuckyRefreshHandler> logger) : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        if (player.Profile.Grades < rules.Alchemy.MinPlayerLevel.Value)
        {
            logger.LogDebug("Player {PlayerId} asked for the alchemy below level {Level}", player.PlayerId, rules.Alchemy.MinPlayerLevel.Value);
            return ValueTask.CompletedTask;
        }

        _ = player.SendAsync(Opcode.LuckyRefreshed, packets.Refreshed(player, 0));

        return ValueTask.CompletedTask;
    }
}
