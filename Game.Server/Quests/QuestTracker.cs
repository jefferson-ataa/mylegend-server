using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Quests;

public sealed class QuestTracker(TemplateCatalog templates, GameRules rules, QuestPackets packets, ILogger<QuestTracker> logger) : IPlayerListener
{
    public void Attach(GamePlayer player)
    {
        foreach (var quest in player.Quests.All.Where(quest => quest.Accepted))
        {
            Track(player, quest.QuestId);
        }

        player.EventsHandled += SendChanged;
    }

    public BaseQuest? Track(GamePlayer player, int questId)
    {
        if (templates.Find<QuestTempInfo>(questId) is not { } template)
        {
            logger.LogWarning("Player {PlayerId} has quest {QuestId}, which has no template", player.PlayerId, questId);
            return null;
        }

        var conditions = templates.All<QuestConditionInfo>()
            .Where(condition => condition.TemplateId == questId)
            .OrderBy(condition => condition.RowNumber);
        var quest = new BaseQuest(template, conditions, CreateCondition);

        player.Quests.Track(quest);
        quest.AddToPlayer(player);

        return quest;
    }

    public void Untrack(GamePlayer player, int questId) => player.Quests.Untrack(questId)?.RemoveFromPlayer(player);

    public BaseCondition CreateCondition(BaseQuest quest, QuestConditionInfo info, int index) =>
        info.CondictionType switch
        {
            (int)QuestConditionType.PlayerGrade => new OwnGradeCondition(quest, info, index),
            (int)QuestConditionType.BuildingGrade => new BuildingGradeCondition(quest, info, index, templates),
            (int)QuestConditionType.RecruitPawn => new RecruitPawnCondition(quest, info, index),
            (int)QuestConditionType.OccupyLand => new OccupyLandCondition(quest, info, index),
            (int)QuestConditionType.CompleteCampaign => new CompleteCampaignCondition(quest, info, index),
            (int)QuestConditionType.TutorialStep => new TutorialStepCondition(quest, info, index),
            27 or 28 or 32 or 49 => new ItemCondition(quest, info, index, rules.Quests.ItemConditionsConsumeItems.Value),
            4 or 8 or 9 or 11 or 12 or 13 or 15 or 16 or 17 or 18 or 19 or 20 or 24 or 25 or 26 or 30 or 31 or 35 or 36
                or 40 or 41 or 42 or 43 or 44 or 45 or 46 or 47 or 48 or 50 or 52 or 53 or 54 or 55 or 56 or 57 or 58 or 59
                or 60 or 61 or 62 or 63 or 64 or 65 or 66 or 67 or 68 or 69 or 70 or 71 or 72 or 74 or 75 or 77 or 79 or 80
                or 81 or 82 or 86 or 87 or 88 or 89 or 90 or 91 or 92 or 93 => new UntrackedCountCondition(quest, info, index),
            5 or 6 or 10 or 21 or 22 or 29 or 33 or 34 or 37 or 38 or 39 or 51 or 76 or 78 or 85 => new ClientOnlyCondition(quest, info, index, logger),
            _ => new UncheckedCondition(quest, info, index),
        };

    private void SendChanged(GamePlayer player)
    {
        var changed = player.Quests.TakeChanged();

        if (changed.Count > 0)
        {
            _ = player.SendAsync(Opcode.QuestUpdated, packets.Updated(player, changed));
        }
    }
}
