using com.road.yishi.proto.battle;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.BattleLoadOver)]
public sealed class BattleLoadOverHandler(ILogger<BattleLoadOverHandler> logger) : PlayerPacketHandler<LoadOverMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, LoadOverMsg message)
    {
        if (player.Battle.Current is not { Loaded: false } fight || fight.BattleId != message.BattleId)
        {
            logger.LogDebug(
                "Player {PlayerId} finished loading battle {BattleId}, which is not the one waiting to start",
                player.PlayerId,
                message.BattleId);

            return ValueTask.CompletedTask;
        }

        fight.Loaded = true;
        _ = player.SendAsync(Opcode.BattleStart, BattlePackets.Start(fight));

        return ValueTask.CompletedTask;
    }
}
