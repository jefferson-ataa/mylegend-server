using Game.Database.Users;
using Game.Server.GameObjects;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Storage;

[PlayerLoader(Order = 40)]
public sealed class QuestsLoader(UserDbContext database) : IPlayerLoader<PlayerQuests>
{
    public async ValueTask<PlayerQuests?> LoadAsync(int playerId, CancellationToken cancellationToken) =>
        new(await database.Quests
            .AsNoTracking()
            .Where(quest => quest.PlayerId == playerId)
            .OrderBy(quest => quest.QuestId)
            .Select(quest => new PlayerQuests.Quest(
                quest.QuestId,
                quest.Condition1,
                quest.Condition2,
                quest.Condition3,
                quest.Condition4,
                quest.RepeatFinish,
                quest.AddedAt,
                quest.Accepted,
                quest.CompletedAt))
            .ToListAsync(cancellationToken));
}
