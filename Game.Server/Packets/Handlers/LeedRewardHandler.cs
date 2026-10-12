using com.road.yishi.proto.item;
using com.road.yishi.proto.leed;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LeedReward)]
public sealed class LeedRewardHandler(
    TemplateCatalog templates,
    GameRules rules,
    TimeProvider clock,
    LeedPackets leedPackets,
    ItemCreator itemCreator,
    ItemPackets itemPackets,
    LoginPackets loginPackets,
    ILogger<LeedRewardHandler> logger) : PlayerPacketHandler<LeedFinishedReqMsg>
{
    private const int GoldTemplateId = -100;
    private const int StrategyTemplateId = -300;

    protected override async ValueTask HandleAsync(GameClient client, GamePlayer player, LeedFinishedReqMsg message)
    {
        var guide = rules.DailyGuide;
        var site = message.Site;
        var dayStart = leedPackets.DayStart();
        var profile = player.Profile;
        var drops = templates.All<LeedDropInfo>().Where(drop => drop.Site == site).ToList();
        var items = drops.Where(drop => drop.ItemId > 0).ToList();
        var total = leedPackets.Total(player);

        if (site < 1
            || site > guide.BoxPoints.Value.Count
            || total < guide.BoxPoints.Value[site - 1]
            || (profile.BoxesOpened(dayStart) & 1 << site) != 0
            || drops.Count == 0
            || items.Count > player.Items.FreeCount(BagType.General, rules.Items.GeneralBagSize.Value))
        {
            logger.LogWarning("Player {PlayerId} cannot open daily box {Site} with {Total} activity", player.PlayerId, site, total);
            return;
        }

        profile.OpenBox(site, clock.GetLocalNow().DateTime, dayStart);

        var gold = drops.Where(drop => drop.ItemId == GoldTemplateId).Sum(drop => drop.Count);
        var created = new List<PlayerItems.Item>();

        foreach (var drop in items)
        {
            if (await itemCreator.CreateInBagAsync(player, templates.Get<ItemTempInfo>(drop.ItemId), drop.Count, guide.RewardsBound.Value, client.ConnectionAborted) is { } item)
            {
                created.Add(item);
            }
        }

        if (created.Count > 0)
        {
            var moved = new ItemMovedListMsg();
            moved.Moveds.AddRange(created.OrderBy(item => item.Pos).Select(item => itemPackets.Moved(player.PlayerId, item, isNew: true)));
            _ = player.SendAsync(Opcode.ItemMoved, moved);
        }

        if (gold > 0)
        {
            var castle = player.Castle;
            castle.UpdateGold(templates, rules.Gold, player.Buildings, clock.GetUtcNow().UtcDateTime);
            castle.Earn(gold, 0, guide.GoldCappedByMax.Value);
            _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));
        }

        var strategy = drops.Where(drop => drop.ItemId == StrategyTemplateId).Sum(drop => (long)drop.Count);

        if (strategy > 0)
        {
            profile.EarnStrategy(strategy);
            _ = player.SendAsync(Opcode.PlayerInfo, loginPackets.PlayerInfo(player));
        }

        _ = player.SendAsync(Opcode.LeedRewarded, new LeedFinishedRspMsg { Result = true, Site = site, leedProcess = profile.BoxesOpened(dayStart) });

        foreach (var drop in drops.Where(drop => drop.ItemId < 0 && drop.ItemId is not GoldTemplateId and not StrategyTemplateId))
        {
            logger.LogWarning("Daily box {Site} gives resource {Resource} x{Amount}, which the server does not credit yet", site, drop.ItemId, drop.Count);
        }

        logger.LogInformation("Player {PlayerId} opened daily box {Site}: {Gold} gold, {Strategy} spirits, {Items} items", player.PlayerId, site, gold, strategy, created.Count);
    }
}
