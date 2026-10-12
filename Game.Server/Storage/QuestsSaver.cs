using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Storage;

[PlayerSaver(Order = 40)]
public sealed class QuestsSaver(UserDbContext database) : IPlayerSaver<PlayerQuests>
{
    public Action? Stage(int playerId, PlayerQuests quests)
    {
        foreach (var quest in quests.All)
        {
            database.Attach(new Quest
                {
                    PlayerId = playerId,
                    QuestId = quest.QuestId,
                    Condition1 = quest.Condition1,
                    Condition2 = quest.Condition2,
                    Condition3 = quest.Condition3,
                    Condition4 = quest.Condition4,
                    RepeatFinish = quest.RepeatFinish,
                    AddedAt = quest.AddedAt,
                })
                .Modified(
                    nameof(Quest.Condition1),
                    nameof(Quest.Condition2),
                    nameof(Quest.Condition3),
                    nameof(Quest.Condition4),
                    nameof(Quest.RepeatFinish));
        }

        return null;
    }
}
