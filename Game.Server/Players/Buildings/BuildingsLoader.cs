using Game.Database.Users;
using Game.Server.Players.Storage;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Players.Buildings;

[PlayerLoader(Order = 20)]
public sealed class BuildingsLoader(UserDbContext database) : IPlayerLoader<PlayerBuildings>
{
    public async ValueTask<PlayerBuildings?> LoadAsync(int playerId, CancellationToken cancellationToken) =>
        new(await database.Buildings
            .AsNoTracking()
            .Where(building => building.Castle.PlayerId == playerId)
            .OrderByDescending(building => building.Id)
            .Select(building => new PlayerBuildings.Building(building.Id, building.TemplateId, building.Property1, building.Property2))
            .ToListAsync(cancellationToken));
}
