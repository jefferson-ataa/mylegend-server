using com.road.yishi.proto.battle;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.BattleUseSkill)]
public sealed class BattleSkillHandler(BattleRunner runner, ILogger<BattleSkillHandler> logger) : PlayerPacketHandler<UseSkillMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, UseSkillMsg message)
    {
        if (player.Battle.Current is not { } fight || fight.BattleId != message.BattleId)
        {
            logger.LogDebug("Player {PlayerId} asked for a skill in battle {BattleId}, which is not the current one", player.PlayerId, message.BattleId);

            return ValueTask.CompletedTask;
        }

        runner.UseSkill(player, fight, message.HeroId, message.SkillId);

        return ValueTask.CompletedTask;
    }
}
