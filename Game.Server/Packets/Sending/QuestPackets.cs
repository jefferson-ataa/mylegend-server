using System.Globalization;
using com.road.yishi.proto.quest;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public sealed class QuestPackets(TimeProvider clock)
{
    public QuestUpdatedRspMsg Updated(GamePlayer player, IEnumerable<PlayerQuests.Quest> quests)
    {
        var questSite = player.Profile.QuestSite;
        var message = new QuestUpdatedRspMsg
        {
            StatesLength = questSite.Length,
            States = questSite.ToArray(),
        };

        message.Quests.AddRange(quests.Select(Info));

        return message;
    }

    private QuestInfo Info(PlayerQuests.Quest quest)
    {
        var info = new QuestInfo
        {
            TemplateId = quest.QuestId,
            IsComplete = false,
            Condition1 = quest.Condition1,
            Condition2 = quest.Condition2,
            Condition3 = quest.Condition3,
            Condition4 = quest.Condition4,
            RepeatFinish = quest.RepeatFinish,
            IsSelect = false,
            AddDate = Format(quest.AddedAt),
        };

        if (!quest.Accepted && quest.CompletedAt is { } completedAt)
        {
            info.IsAccept = false;
            info.CompletedDate = Format(completedAt);
        }

        return info;
    }

    private string Format(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), clock.LocalTimeZone)
            .ToString(ServerSettings.DateFormat, CultureInfo.InvariantCulture);
}
