using Game.Database.Users;
using Game.Server.GameObjects;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Storage;

[PlayerLoader(Order = 45)]
public sealed class LeedsLoader(UserDbContext database) : IPlayerLoader<PlayerLeeds>
{
    public async ValueTask<PlayerLeeds?> LoadAsync(int playerId, CancellationToken cancellationToken) =>
        new(await database.Leeds
            .AsNoTracking()
            .Where(leed => leed.PlayerId == playerId)
            .Select(leed => new PlayerLeeds.Leed(leed.TemplateId, leed.CurrentCount, leed.IsComplete, leed.BeginDate))
            .ToListAsync(cancellationToken));
}
