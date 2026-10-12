using com.road.yishi.proto.quest;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Game.Server.Quests;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.QuestAdd)]
public sealed class QuestAddHandler(
    TemplateCatalog templates,
    GameRules rules,
    TimeProvider clock,
    QuestPackets packets,
    CampaignScripts campaignScripts,
    QuestTracker tracker,
    CampaignScriptPackets campaignScriptPackets,
    ILogger<QuestAddHandler> logger) : PlayerPacketHandler<QuestAddedMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, QuestAddedMsg message)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var localNow = clock.GetLocalNow().DateTime;
        var accepted = new List<PlayerQuests.Quest>();

        foreach (var questId in (message.QuestIds ?? []).Distinct())
        {
            if (templates.Find<QuestTempInfo>(questId) is not { } template || !IsAvailable(player, template, localNow))
            {
                logger.LogWarning("Player {PlayerId} asked for quest {QuestId}, which is not available to them", player.PlayerId, questId);
                continue;
            }

            var quest = player.Quests.Find(questId) is { Accepted: false } done
                ? player.Quests.AcceptAgain(questId, now, SameGameDay(done, localNow))
                : new PlayerQuests.Quest(questId, 0, 0, 0, 0, 0, now);

            if (quest.Accepted && player.Quests.Find(questId) is null)
            {
                player.Quests.Add(quest);
            }

            tracker.Track(player, questId);

            accepted.Add(quest);
        }

        if (accepted.Count > 0)
        {
            var unlocks = campaignScripts.QuestUnlocks
                .Where(unlock => player.Campaign.IsOn(unlock.MapId) && accepted.Any(quest => quest.QuestId == unlock.QuestId));

            foreach (var unlock in unlocks)
            {
                campaignScriptPackets.OpenNode(player, unlock.CampDataId, unlock.State);
            }

            _ = player.SendAsync(Opcode.QuestUpdated, packets.Updated(player, accepted));

            logger.LogInformation(
                "Player {PlayerId} accepted quests {QuestIds}",
                player.PlayerId,
                string.Join(',', accepted.Select(quest => quest.QuestId)));
        }

        return ValueTask.CompletedTask;
    }

    private bool IsAvailable(GamePlayer player, QuestTempInfo template, DateTime localNow)
    {
        var profile = player.Profile;

        if (localNow < template.StartDate
            || (rules.Quests.EnforceEndDate.Value && localNow > template.EndDate)
            || profile.Grades < template.NeedMinLevel
            || profile.Grades > template.NeedMaxLevel
            || player.Quests.FindAccepted(template.TemplateId) is not null
            || (!template.IsRepeat && profile.HasFinishedQuest(template.TemplateId))
            || (template.IsRepeat && player.Quests.Find(template.TemplateId) is { } done
                && SameGameDay(done, localNow) && done.RepeatFinish >= template.RepeatMax)
            || template.IsLeague)
        {
            return false;
        }

        var preQuests = template.PreQuestId.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (preQuests.Any(pre => !int.TryParse(pre, out var preId)
                || (templates.Find<QuestTempInfo>(preId) is not null && !profile.HasFinishedQuest(preId))))
        {
            return false;
        }

        return template.NeedBuildingTemp == 0 || NeedsTheBuildingUpgrade(player, template.NeedBuildingTemp);
    }

    private bool SameGameDay(PlayerQuests.Quest done, DateTime localNow) =>
        done.CompletedAt is { } completedAt
        && PlayerQuests.SameGameDay(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(completedAt, DateTimeKind.Utc), clock.LocalTimeZone), localNow, rules.Quests.RepeatResetHour.Value);

    private bool NeedsTheBuildingUpgrade(GamePlayer player, int needBuildingTemp)
    {
        if (templates.Find<BuildingTempInfo>(needBuildingTemp) is not { } needed)
        {
            return false;
        }

        return player.Buildings.All
            .Select(building => templates.Get<BuildingTempInfo>(building.TemplateId))
            .Any(current => current.SonType == needed.SonType && needed.BuildingGrade > current.BuildingGrade);
    }
}
