using Game.Database.Users;
using Game.Server.GameObjects;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Storage;

[PlayerLoader(Order = 60)]
public sealed class LandsLoader(UserDbContext database) : IPlayerLoader<PlayerLands>
{
    public async ValueTask<PlayerLands?> LoadAsync(int playerId, CancellationToken cancellationToken) =>
        new(await database.Lands
            .AsNoTracking()
            .Where(land => land.PlayerId == playerId)
            .OrderBy(land => land.LandId)
            .Select(land => new PlayerLands.Land(land.LandId, land.OccupiedAt, land.YieldedAt))
            .ToListAsync(cancellationToken));
}
