using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.RefiningSoulRefresh)]
public sealed class RefiningSoulRefreshHandler(RefiningSoulPackets packets, ILogger<RefiningSoulRefreshHandler> logger) : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        if (player.Profile.Grades < packets.MinPlayerLevel)
        {
            logger.LogDebug("Player {PlayerId} asked for the summoning below level {Level}", player.PlayerId, packets.MinPlayerLevel);
            return ValueTask.CompletedTask;
        }

        _ = player.SendAsync(Opcode.RefiningSoulRefreshed, packets.Refreshed(player, 0));

        return ValueTask.CompletedTask;
    }
}
