using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Storage;

[PlayerSaver(Order = 45)]
public sealed class LeedsSaver(UserDbContext database) : IPlayerSaver<PlayerLeeds>
{
    public Action? Stage(int playerId, PlayerLeeds leeds)
    {
        var inserted = new List<int>();

        foreach (var leed in leeds.All)
        {
            var row = new Leed
            {
                PlayerId = playerId,
                TemplateId = leed.TemplateId,
                CurrentCount = leed.CurrentCount,
                IsComplete = leed.IsComplete,
                BeginDate = leed.BeginDate,
            };

            if (leeds.IsStored(leed.TemplateId))
            {
                database.Attach(row).Modified(nameof(Leed.CurrentCount), nameof(Leed.IsComplete), nameof(Leed.BeginDate));
            }
            else
            {
                database.Leeds.Add(row);
                inserted.Add(leed.TemplateId);
            }
        }

        return inserted.Count == 0 ? null : () => leeds.MarkStored(inserted);
    }
}
