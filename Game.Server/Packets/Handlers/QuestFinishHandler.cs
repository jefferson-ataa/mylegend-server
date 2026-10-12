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
    ILogger<QuestFinishHandler> logger) : PlayerPacketHandler<QuestFinishedReqMsg>
{
    private static readonly HashSet<int> CountedConditionTypes =
    [
        3, 4, 7, 8, 9, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 24, 25, 26, 30, 31, 35, 36, 40, 41, 42, 43, 44, 45, 46, 47, 48,
        50, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 74, 75, 77, 79, 80, 81, 82,
        86, 87, 88, 89, 90, 91, 92, 93,
    ];

    private static readonly HashSet<int> ClientOnlyConditionTypes =
    [
        5, 6, 10, 21, 22, 27, 28, 29, 32, 33, 34, 37, 38, 39, 49, 51, 76, 78, 85,
    ];

    protected override async ValueTask HandleAsync(GameClient client, GamePlayer player, QuestFinishedReqMsg message)
    {
        var questId = message.TemplateId;

        if (player.Quests.Find(questId) is not { } quest || templates.Find<QuestTempInfo>(questId) is not { } template)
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

        var castle = player.Castle;
        castle.UpdateGold(templates, rules.Gold, player.Buildings, clock.GetUtcNow().UtcDateTime);
        castle.Earn(template.RewardGold, template.RewardCrystal, rules.Quests.RewardGoldCappedByMax.Value);

        var levels = player.Profile.GainExperience(templates, template.RewardPlayGP, rules.Experience.DiscardAtMaxLevel.Value);
        player.Profile.FinishQuest(questId);
        player.Quests.Remove(questId);

        if (template.RewardGold > 0 || template.RewardCrystal > 0)
        {
            _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));
        }

        _ = player.SendAsync(Opcode.QuestUpdated, packets.Updated(player, []));
        _ = player.SendAsync(Opcode.QuestFinished, new QuestFinishedRspMsg { TemplateId = questId });

        if (template.RewardPlayGP > 0)
        {
            _ = player.SendAsync(Opcode.PlayerInfo, playerPackets.Experience(player));
        }

        if (levels > 0)
        {
            var created = await creator.CreateUnlockedByLevelAsync(player, client.ConnectionAborted);

            if (created.Count > 0)
            {
                _ = player.SendAsync(Opcode.BuildingInfoList, BuildingPackets.Changed(player, created));
            }
        }

        logger.LogInformation(
            "Player {PlayerId} finished quest {QuestId}: {Gold} gold, {Crystals} crystals, {Gp} GP ({Levels} levels up, now level {Grades}); item rewards are not credited yet",
            player.PlayerId,
            questId,
            template.RewardGold,
            template.RewardCrystal,
            template.RewardPlayGP,
            levels,
            player.Profile.Grades);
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
