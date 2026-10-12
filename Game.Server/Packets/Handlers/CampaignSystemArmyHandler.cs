using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CampaignSystemArmyReq)]
public sealed class CampaignSystemArmyHandler(
    CampaignScripts scripts,
    ILogger<CampaignSystemArmyHandler> logger) : PlayerPacketHandler<CampaignReqMsg>
{
    private const int EnemySide = 2;

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, CampaignReqMsg message)
    {
        var mapId = message.ParaInt1;

        if (!player.Campaign.IsOn(mapId))
        {
            logger.LogWarning("Player {PlayerId} asked for the armies of campaign map {MapId}, which they are not on", player.PlayerId, mapId);
            return ValueTask.CompletedTask;
        }

        var battles = scripts.Of(mapId)
            .OrderBy(node => node.CampDataId)
            .SelectMany(node => node.Steps.SelectMany(step => step.Actions))
            .Where(action => action.Type == CampaignActionType.Battle)
            .ToList();
        var armies = new SystemArmyMsg
        {
            HeroTemplateds = battles
                .SelectMany(battle => battle.Heroes ?? [])
                .Where(hero => hero.Side == EnemySide)
                .Select(hero => hero.TempId)
                .Distinct()
                .ToArray(),
            SoldierTemplateds = battles
                .SelectMany(battle => battle.Soldiers ?? [])
                .Where(soldier => soldier.Side == EnemySide)
                .Select(soldier => soldier.TempId)
                .Distinct()
                .ToArray(),
        };

        _ = player.SendAsync(Opcode.CampaignSystemArmy, armies);

        return ValueTask.CompletedTask;
    }
}
