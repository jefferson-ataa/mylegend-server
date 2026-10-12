using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CastleUpdateReq)]
public sealed class CastleUpdateHandler(TemplateCatalog templates, GameRules rules, OuterCityLands lands, TimeProvider clock) : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        player.Castle.UpdateGold(templates, rules.Gold, player.Buildings, now);

        var collected = rules.OuterCity.LandsYieldGold.Value ? player.Lands.CollectYields(now, LandYield) : 0;

        if (collected > 0)
        {
            player.Castle.Earn(collected, 0, rules.Quests.RewardGoldCappedByMax.Value);
        }

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));

        if (collected > 0)
        {
            _ = player.SendAsync(Opcode.CastleLands, OuterCityPackets.Lands(player, lands, templates, rules.OuterCity));
        }

        return ValueTask.CompletedTask;
    }

    private (int RefreshSeconds, int Yield)? LandYield(int landId)
    {
        if (lands.All.FirstOrDefault(land => land.Id == landId) is not { } land)
        {
            return null;
        }

        var template = templates.Get<MapPhysicsTempInfo>(land.TemplateId);

        return (template.RefreshTime, template.Property4);
    }
}
