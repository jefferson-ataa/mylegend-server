using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.FightSpecialBoss)]
public sealed class FightSpecialBossHandler(
    CampaignScripts scripts,
    GameRules rules,
    ArmyPackets armyPackets,
    BattlePackets battlePackets,
    ILogger<FightSpecialBossHandler> logger) : PlayerPacketHandler<EmptyMessage>
{
    private const string SpecialBattle = "fightSpecialBoss";

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        if (player.Profile.NoviceProcess >= rules.Tutorial.SpecialBattleBeforeNovice.Value
            || player.Battle.Current is not null
            || !scripts.SpecialBattles.TryGetValue(SpecialBattle, out var setup))
        {
            logger.LogWarning(
                "Player {PlayerId} asked for the special battle at tutorial step {NoviceProcess}",
                player.PlayerId,
                player.Profile.NoviceProcess);

            return ValueTask.CompletedTask;
        }

        var fight = player.Battle.Start(setup.MapTempId, 0, setup, []);

        _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Fighting));
        _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Fighting));
        _ = player.SendAsync(Opcode.BattlePrepare, battlePackets.Prepare(player, fight));

        logger.LogInformation("Player {PlayerId} started the special battle {BattleId}", player.PlayerId, fight.BattleId);

        return ValueTask.CompletedTask;
    }
}
