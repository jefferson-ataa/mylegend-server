using System.Globalization;
using com.road.yishi.proto.chat;
using com.road.yishi.proto.item;
using com.road.yishi.proto.quest;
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

[Packet(Opcode.QuestFinish)]
public sealed class QuestFinishHandler(
    TemplateCatalog templates,
    GameRules rules,
    TimeProvider clock,
    QuestPackets packets,
    PlayerPackets playerPackets,
    BuildingCreator creator,
    ItemCreator itemCreator,
    ItemPackets itemPackets,
    BuildQueuePackets queuePackets,
    ILogger<QuestFinishHandler> logger) : PlayerPacketHandler<QuestFinishedReqMsg>
{
    private const int NoticeChannel = 7;
    private const int AnyJob = 0;

    private static readonly HashSet<int> CountedConditionTypes =
    [
        3, 4, 7, 8, 9, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 24, 25, 26, 30, 31, 35, 36, 40, 41, 42, 43, 44, 45, 46, 47, 48,
        50, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 74, 75, 77, 79, 80, 81, 82,
        86, 87, 88, 89, 90, 91, 92, 93,
    ];

    private static readonly HashSet<int> ClientOnlyConditionTypes =
    [
        5, 6, 10, 21, 22, 29, 33, 34, 37, 38, 39, 51, 76, 78, 85,
    ];

    private static readonly HashSet<int> ItemConditionTypes = [27, 28, 32, 49];

    protected override async ValueTask HandleAsync(GameClient client, GamePlayer player, QuestFinishedReqMsg message)
    {
        var questId = message.TemplateId;

        if (player.Quests.FindAccepted(questId) is not { } quest || templates.Find<QuestTempInfo>(questId) is not { } template)
        {
            logger.LogWarning("Player {PlayerId} tried to finish quest {QuestId}, which they have not accepted", player.PlayerId, questId);
            return;
        }

        var conditions = templates.All<QuestConditionInfo>()
            .Where(condition => condition.TemplateId == questId)
            .OrderBy(condition => condition.RowNumber)
            .ToList();

        if (conditions.Count == 0 || conditions.Select((condition, index) => IsMet(player, quest, condition, index)).Any(met => !met))
        {
            logger.LogWarning("Player {PlayerId} tried to finish quest {QuestId} before meeting its conditions", player.PlayerId, questId);
            return;
        }

        var rewards = RewardItems(player, questId, message.RewardItemId);
        var cells = rewards.Sum(reward => Stacks(reward.Template, reward.Count).Count());

        if (cells > player.Items.FreeCount(BagType.General, rules.Items.GeneralBagSize.Value))
        {
            logger.LogWarning("Player {PlayerId} has no room in the bag for the {Cells} rewards of quest {QuestId}", player.PlayerId, cells, questId);
            return;
        }

        var handedIn = rules.Quests.ItemConditionsConsumeItems.Value
            ? conditions
                .Where(condition => ItemConditionTypes.Contains(condition.CondictionType))
                .SelectMany(condition => player.Items.TakeFromBag(int.Parse(condition.Para1, CultureInfo.InvariantCulture), condition.Para2))
                .ToList()
            : [];

        var castle = player.Castle;
        castle.UpdateGold(templates, rules.Gold, player.Buildings, clock.GetUtcNow().UtcDateTime);
        castle.Earn(template.RewardGold, template.RewardCrystal, rules.Quests.RewardGoldCappedByMax.Value);

        var levels = player.Profile.GainExperience(templates, template.RewardPlayGP, rules.Experience.DiscardAtMaxLevel.Value);
        player.Profile.FinishQuest(questId);
        if (template.IsRepeat)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var sameGameDay = quest.CompletedAt is { } lastTime
                && PlayerQuests.SameGameDay(
                    TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(lastTime, DateTimeKind.Utc), clock.LocalTimeZone),
                    clock.GetLocalNow().DateTime,
                    rules.Quests.RepeatResetHour.Value);
            player.Quests.CompleteRepeatable(questId, now, sameGameDay);
        }
        else
        {
            player.Quests.Remove(questId);
        }

        if (template.RewardGold > 0 || template.RewardCrystal > 0)
        {
            _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));
        }

        _ = player.SendAsync(Opcode.QuestUpdated, packets.Updated(player, []));

        if (handedIn.Count > 0)
        {
            var taken = new ItemMovedListMsg();
            taken.Moveds.AddRange(handedIn.Select(hand => hand.Left is { } left
                ? itemPackets.Moved(player.PlayerId, left, isNew: false)
                : ItemPackets.Removed(hand.Taken.BagType, hand.Taken.ObjectId, hand.Taken.Pos)));
            _ = player.SendAsync(Opcode.ItemMoved, taken);
        }

        if (rewards.Count > 0)
        {
            await GiveAsync(client, player, rewards);
        }

        _ = player.SendAsync(Opcode.QuestFinished, new QuestFinishedRspMsg { TemplateId = questId });

        if (template.RewardPlayGP > 0)
        {
            _ = player.SendAsync(Opcode.PlayerInfo, playerPackets.Experience(player));
        }

        if (levels > 0)
        {
            var queues = player.BuildQueue.All.Count;
            var created = await creator.CreateUnlockedByLevelAsync(player, client.ConnectionAborted);

            if (created.Count > 0)
            {
                _ = player.SendAsync(Opcode.BuildingInfoList, BuildingPackets.Changed(player, created));
            }

            if (player.BuildQueue.All.Count != queues)
            {
                _ = player.SendAsync(Opcode.BuildingOrderSend, queuePackets.List(player));
            }
        }

        logger.LogInformation(
            "Player {PlayerId} finished quest {QuestId}: {Gold} gold, {Crystals} crystals, {Gp} GP ({Levels} levels up, now level {Grades}), {Items} item rewards",
            player.PlayerId,
            questId,
            template.RewardGold,
            template.RewardCrystal,
            template.RewardPlayGP,
            levels,
            player.Profile.Grades,
            rewards.Count);
    }

    private List<(ItemTempInfo Template, int Count)> RewardItems(GamePlayer player, int questId, int selectedItemId)
    {
        var job = templates.Get<GameHeroTempInfo>(player.Profile.Pic).Job;

        return templates.All<QuestGoods>()
            .Where(goods => goods.TemplateId == questId
                && (goods.ToJob == AnyJob || goods.ToJob == job)
                && (!goods.IsSelect || goods.RewardItemID == selectedItemId))
            .OrderBy(goods => goods.RowNumber)
            .Select(goods => (templates.Get<ItemTempInfo>(goods.RewardItemID), goods.RewardItemCount))
            .ToList();
    }

    private static IEnumerable<int> Stacks(ItemTempInfo template, int count)
    {
        var stack = Math.Max(1, template.MaxCount);

        for (var left = count; left > 0; left -= stack)
        {
            yield return Math.Min(left, stack);
        }
    }

    private async Task GiveAsync(GameClient client, GamePlayer player, List<(ItemTempInfo Template, int Count)> rewards)
    {
        var moved = new ItemMovedListMsg();

        foreach (var (template, count) in rewards)
        {
            foreach (var stack in Stacks(template, count))
            {
                if (await itemCreator.CreateInBagAsync(player, template, stack, rules.Items.QuestRewardsBound.Value, client.ConnectionAborted) is { } item)
                {
                    moved.Moveds.Add(itemPackets.Moved(player.PlayerId, item, isNew: true));
                }
            }
        }

        var items = rules.Items;
        var obtained = string.Join(
            items.ObtainedSeparator.Value,
            rewards.Select(reward => string.Format(CultureInfo.InvariantCulture, items.ObtainedItemFormat.Value, reward.Template.TemplateName, reward.Count)));

        _ = player.SendAsync(Opcode.ItemMoved, moved);
        _ = player.SendAsync(Opcode.ChatNotice, new ChatChannelMsg
        {
            Channel = NoticeChannel,
            EncodeMsg = string.Format(CultureInfo.InvariantCulture, items.ObtainedMessage.Value, obtained),
        });
    }

    private bool IsMet(GamePlayer player, PlayerQuests.Quest quest, QuestConditionInfo condition, int index)
    {
        _ = int.TryParse(condition.Para1, out var para1);

        switch (condition.CondictionType)
        {
            case (int)QuestConditionType.PlayerGrade:
                return player.Profile.Grades >= condition.Para2;
            case (int)QuestConditionType.BuildingGrade:
                return player.Buildings.All
                    .Select(building => templates.Get<BuildingTempInfo>(building.TemplateId))
                    .Any(building => building.SonType == para1 && building.BuildingGrade >= condition.Para2);
            case (int)QuestConditionType.TutorialStep:
                return player.Profile.NoviceProcess > para1;
        }

        if (ItemConditionTypes.Contains(condition.CondictionType))
        {
            return player.Items.CountInBag(para1) >= condition.Para2;
        }

        if (CountedConditionTypes.Contains(condition.CondictionType))
        {
            return ConditionValue(quest, index) >= condition.Para2;
        }

        if (ClientOnlyConditionTypes.Contains(condition.CondictionType))
        {
            logger.LogWarning(
                "Quest {QuestId} has condition type {ConditionType}, which the server cannot check yet",
                quest.QuestId,
                condition.CondictionType);

            return false;
        }

        return true;
    }

    private static int ConditionValue(PlayerQuests.Quest quest, int index) =>
        index switch
        {
            0 => quest.Condition1,
            1 => quest.Condition2,
            2 => quest.Condition3,
            3 => quest.Condition4,
            _ => 0,
        };
}
