using System.Globalization;
using com.road.yishi.proto.chat;
using com.road.yishi.proto.item;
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

[Packet(Opcode.ItemUse)]
public sealed class ItemUseHandler(
    TemplateCatalog templates,
    GameRules rules,
    TimeProvider clock,
    ItemCreator itemCreator,
    ItemPackets itemPackets,
    ArmyPackets armyPackets,
    LoginPackets loginPackets,
    ILogger<ItemUseHandler> logger) : PlayerPacketHandler<ItemUseMsg>
{
    private const int GradePackSonType = 298;
    private const int PotionSonType = 203;
    private const int EnergyPotion = 5;
    private const int GoldTemplateId = -100;
    private const int GiftTokenTemplateId = -500;
    private const int NoticeChannel = 7;
    private const int SystemChannel = 3;

    protected override async ValueTask HandleAsync(GameClient client, GamePlayer player, ItemUseMsg message)
    {
        var items = player.Items;

        if (message.BagType != (int)BagType.General
            || items.At(message.BagType, 0, message.Pos) is not { } item
            || templates.Find<ItemTempInfo>(item.TemplateId) is not { } template
            || template.NeedGrades > player.Profile.Grades)
        {
            logger.LogWarning("Player {PlayerId} cannot use the item at bag {BagType} position {Pos}", player.PlayerId, message.BagType, message.Pos);
            return;
        }

        switch (template)
        {
            case { SonType: PotionSonType, Property1: EnergyPotion }:
                DrinkEnergy(player, item, template, Math.Clamp(message.Count, 1, item.Count));
                return;

            case { SonType: GradePackSonType }:
                await OpenPackAsync(client, player, item, template);
                return;

            default:
                logger.LogInformation("Player {PlayerId} used item {TemplateId}, which the server does not handle yet", player.PlayerId, item.TemplateId);
                return;
        }
    }

    private void DrinkEnergy(GamePlayer player, PlayerItems.Item potion, ItemTempInfo template, int count)
    {
        var campaigns = rules.Campaigns;
        var profile = player.Profile;
        profile.RechargeWeary(clock.GetLocalNow().DateTime, campaigns.WearyRechargeHour.Value, campaigns.WearyDailyRecharge.Value, campaigns.WearyMax.Value);

        var gained = profile.DrinkWeary(template.Property2 * count, campaigns.WearyMax.Value, campaigns.WearyDailyPotionLimit.Value);

        if (gained == 0)
        {
            logger.LogWarning("Player {PlayerId} cannot drink energy: {Weary} energy, {WearyLimit} drunk today", player.PlayerId, profile.Weary, profile.WearyLimit);
            return;
        }

        var left = player.Items.Consume(potion.Id, count);
        var used = new ItemMovedListMsg();
        used.Moveds.Add(left is null
            ? ItemPackets.Removed(potion.BagType, potion.ObjectId, potion.Pos)
            : itemPackets.Moved(player.PlayerId, left, isNew: false));

        _ = player.SendAsync(Opcode.ItemMoved, used);
        _ = player.SendAsync(Opcode.PlayerInfo, loginPackets.PlayerInfo(player));

        logger.LogInformation(
            "Player {PlayerId} drank {Count} of potion {TemplateId}: +{Gained} energy, now {Weary} ({WearyLimit} drunk today)",
            player.PlayerId,
            count,
            template.TemplateId,
            gained,
            profile.Weary,
            profile.WearyLimit);
    }

    private async Task OpenPackAsync(GameClient client, GamePlayer player, PlayerItems.Item pack, ItemTempInfo template)
    {
        var items = player.Items;

        var job = templates.Get<GameHeroTempInfo>(player.Profile.Pic).Job;
        var drops = templates.All<GradeDropInfo>()
            .Where(drop => drop.DropId == template.Property1 && drop.Job == job)
            .ToList();
        var given = drops.Where(drop => drop.TemplateId > 0).OrderByDescending(drop => drop.TemplateId).ToList();
        var freed = pack.Count == 1 ? 1 : 0;

        if (drops.Count == 0 || given.Count > items.FreeCount(BagType.General, rules.Items.GeneralBagSize.Value) + freed)
        {
            logger.LogWarning("Player {PlayerId} cannot open pack {TemplateId}: no drops for job {Job} or no room in the bag", player.PlayerId, pack.TemplateId, job);
            return;
        }

        var left = items.Consume(pack.Id, 1);
        var gold = drops.Where(drop => drop.TemplateId == GoldTemplateId).Sum(drop => drop.Data);
        var giftToken = drops.Where(drop => drop.TemplateId == GiftTokenTemplateId).Sum(drop => drop.Data);
        var castle = player.Castle;

        castle.UpdateGold(templates, rules.Gold, player.Buildings, clock.GetUtcNow().UtcDateTime);
        castle.Earn(gold, 0, rules.Items.PackGoldCappedByMax.Value);
        player.Profile.EarnGiftToken(giftToken);
        player.Profile.OpenGradePack(drops[0].Grade);

        var opened = new ItemMovedListMsg();
        opened.Moveds.Add(left is null
            ? ItemPackets.Removed(pack.BagType, pack.ObjectId, pack.Pos)
            : itemPackets.Moved(player.PlayerId, left, isNew: false));

        _ = player.SendAsync(Opcode.ItemMoved, opened);
        _ = player.SendAsync(Opcode.ArmySerial, armyPackets.Serial(player));
        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));

        var created = new List<PlayerItems.Item>();

        foreach (var drop in given)
        {
            if (await itemCreator.CreateInBagAsync(player, templates.Get<ItemTempInfo>(drop.TemplateId), drop.Data, rules.Items.QuestRewardsBound.Value, client.ConnectionAborted) is { } item)
            {
                created.Add(item);
            }
        }

        var moved = new ItemMovedListMsg();
        moved.Moveds.AddRange(created.OrderBy(item => item.Pos).Select(item => itemPackets.Moved(player.PlayerId, item, isNew: true)));
        var notice = Notice(drops);

        _ = player.SendAsync(Opcode.ItemMoved, moved);
        _ = player.SendAsync(Opcode.ChatNotice, new ChatChannelMsg { Channel = NoticeChannel, EncodeMsg = notice });
        _ = player.SendAsync(Opcode.PlayerInfo, loginPackets.PlayerInfo(player));
        _ = player.SendAsync(Opcode.ChatChannel, new ChatChannelMsg { Channel = SystemChannel, EncodeMsg = notice });

        foreach (var drop in drops.Where(drop => drop.TemplateId < 0 && drop.TemplateId is not GoldTemplateId and not GiftTokenTemplateId))
        {
            logger.LogWarning("Pack {TemplateId} gives resource {Resource} x{Amount}, which the server does not credit yet", pack.TemplateId, drop.TemplateId, drop.Data);
        }

        logger.LogInformation(
            "Player {PlayerId} opened pack {TemplateId}: {Gold} gold, {GiftToken} bound diamonds, {Items} items",
            player.PlayerId,
            pack.TemplateId,
            gold,
            giftToken,
            created.Count);
    }

    private string Notice(IEnumerable<GradeDropInfo> drops)
    {
        var items = rules.Items;
        var entries = drops
            .Where(drop => drop.TemplateId is > 0 or GoldTemplateId or GiftTokenTemplateId)
            .OrderBy(drop => drop.TemplateId)
            .Select(drop => drop.TemplateId switch
            {
                GoldTemplateId => string.Format(CultureInfo.InvariantCulture, items.ObtainedGoldFormat.Value, drop.Data.ToString("#,0", CultureInfo.InvariantCulture)),
                GiftTokenTemplateId => string.Format(CultureInfo.InvariantCulture, items.ObtainedGiftTokenFormat.Value, drop.Data),
                _ => string.Format(CultureInfo.InvariantCulture, items.ObtainedItemFormat.Value, templates.Get<ItemTempInfo>(drop.TemplateId).TemplateName, drop.Data),
            });

        return string.Format(CultureInfo.InvariantCulture, items.ObtainedMessage.Value, string.Join(items.ObtainedSeparator.Value, entries));
    }
}
