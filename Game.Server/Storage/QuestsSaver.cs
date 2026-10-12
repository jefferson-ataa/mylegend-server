using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Storage;

[PlayerSaver(Order = 40)]
public sealed class QuestsSaver(UserDbContext database) : IPlayerSaver<PlayerQuests>
{
    public Action? Stage(int playerId, PlayerQuests quests)
    {
        var inserted = new List<int>();

        foreach (var quest in quests.All)
        {
            var row = new Quest
            {
                PlayerId = playerId,
                QuestId = quest.QuestId,
                Condition1 = quest.Condition1,
                Condition2 = quest.Condition2,
                Condition3 = quest.Condition3,
                Condition4 = quest.Condition4,
                RepeatFinish = quest.RepeatFinish,
                AddedAt = quest.AddedAt,
                Accepted = quest.Accepted,
                CompletedAt = quest.CompletedAt,
            };

            if (quests.IsStored(quest.QuestId))
            {
                database.Attach(row).Modified(
                    nameof(Quest.Condition1),
                    nameof(Quest.Condition2),
                    nameof(Quest.Condition3),
                    nameof(Quest.Condition4),
                    nameof(Quest.RepeatFinish),
                    nameof(Quest.AddedAt),
                    nameof(Quest.Accepted),
                    nameof(Quest.CompletedAt));
            }
            else
            {
                database.Quests.Add(row);
                inserted.Add(quest.QuestId);
            }
        }

        var deleted = quests.Removed.ToList();

        foreach (var questId in deleted)
        {
            database.Quests.Remove(new Quest { PlayerId = playerId, QuestId = questId });
        }

        return inserted.Count == 0 && deleted.Count == 0 ? null : () => quests.MarkStored(inserted, deleted);
    }
}
