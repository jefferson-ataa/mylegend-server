using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Storage;

[PlayerSaver(Order = 60)]
public sealed class LandsSaver(UserDbContext database) : IPlayerSaver<PlayerLands>
{
    public Action? Stage(int playerId, PlayerLands lands)
    {
        var inserted = lands.All.Where(land => !lands.IsStored(land.LandId)).ToList();

        foreach (var land in inserted)
        {
            database.Lands.Add(new Land { PlayerId = playerId, LandId = land.LandId, OccupiedAt = land.OccupiedAt });
        }

        return inserted.Count == 0 ? null : () => lands.MarkStored(inserted.Select(land => land.LandId));
    }
}
