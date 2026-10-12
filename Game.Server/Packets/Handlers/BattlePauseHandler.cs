using com.road.yishi.proto.battle;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.BattlePause)]
public sealed class BattlePauseHandler(BattleRunner runner, ILogger<BattlePauseHandler> logger) : PlayerPacketHandler<BattleReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, BattleReqMsg message)
    {
        if (player.Battle.Current is not { } fight || fight.BattleId != message.battleId)
        {
            logger.LogDebug("Player {PlayerId} paused battle {BattleId}, which is not the current one", player.PlayerId, message.battleId);

            return ValueTask.CompletedTask;
        }

        runner.Pause(player, fight);

        return ValueTask.CompletedTask;
    }
}
