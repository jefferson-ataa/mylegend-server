using com.road.yishi.proto.battle;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.BattleResume)]
public sealed class BattleResumeHandler(BattleRunner runner, ILogger<BattleResumeHandler> logger) : PlayerPacketHandler<BattleReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, BattleReqMsg message)
    {
        if (player.Battle.Current is not { } fight || fight.BattleId != message.battleId)
        {
            logger.LogDebug("Player {PlayerId} resumed battle {BattleId}, which is not the current one", player.PlayerId, message.battleId);

            return ValueTask.CompletedTask;
        }

        runner.Resume(player, fight);

        return ValueTask.CompletedTask;
    }
}
