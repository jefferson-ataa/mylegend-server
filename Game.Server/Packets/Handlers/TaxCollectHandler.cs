using com.road.yishi.proto.simple;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.TaxCollect)]
public sealed class TaxCollectHandler(
    TemplateCatalog templates,
    GameRules rules,
    TimeProvider clock,
    ILogger<TaxCollectHandler> logger) : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        var taxes = rules.Taxes;
        var now = clock.GetUtcNow().UtcDateTime;
        var localNow = clock.GetLocalNow().DateTime;
        var buildings = player.Buildings;
        var townHall = buildings.All.FirstOrDefault(building => building.SonType == (int)BuildingType.TownHall);
        var used = townHall is null || player.Profile.TaxesResetSince(localNow, taxes.ResetHour.Value) ? 0 : townHall.Property1;

        if (player.Profile.Grades < taxes.MinPlayerLevel.Value
            || townHall is null
            || used >= townHall.Property2
            || player.BuildQueue.FindIdle(BuildOrderType.Alchemy, now) is not { } order)
        {
            logger.LogWarning("Player {PlayerId} cannot collect taxes ({Used} used today)", player.PlayerId, used);
            return ValueTask.CompletedTask;
        }

        var refinery = buildings.All.FirstOrDefault(building => building.SonType == (int)BuildingType.Refinery);
        var gold = templates.Get<BuildingTempInfo>(townHall.TemplateId).Property1 * taxes.TownHallMultiplier.Value
            + (refinery is null ? 0 : templates.Get<BuildingTempInfo>(refinery.TemplateId).Property1 * taxes.RefineryMultiplier.Value);
        var castle = player.Castle;

        castle.UpdateGold(templates, rules.Gold, buildings, now);
        castle.Earn(gold, 0, taxes.GoldCappedByMax.Value);
        buildings.Replace(townHall with { Property1 = used + 1 });
        player.Profile.Tax(localNow);

        var started = order with { BeginTime = now, NeedTime = taxes.CooldownSeconds.Value };
        player.BuildQueue.Replace(started);

        _ = player.SendAsync(Opcode.TaxCollected, new GoldImposeMsg { LeftImpose = used + 1, MaxImpose = townHall.Property2 });
        _ = player.SendAsync(Opcode.BuildingOrderInfo, BuildQueuePackets.Started(started));
        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));

        logger.LogInformation("Player {PlayerId} collected {Gold} gold of taxes ({Used}/{Max})", player.PlayerId, gold, used + 1, townHall.Property2);

        return ValueTask.CompletedTask;
    }
}
