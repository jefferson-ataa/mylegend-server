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

        foreach (var land in lands.All)
        {
            var row = new Land { PlayerId = playerId, LandId = land.LandId, OccupiedAt = land.OccupiedAt, YieldedAt = land.YieldedAt };

            if (lands.IsStored(land.LandId))
            {
                database.Attach(row).Modified(nameof(Land.YieldedAt));
            }
            else
            {
                database.Lands.Add(row);
            }
        }

        var deleted = lands.Removed.ToList();

        foreach (var landId in deleted)
        {
            database.Lands.Remove(new Land { PlayerId = playerId, LandId = landId });
        }

        return inserted.Count == 0 && deleted.Count == 0
            ? null
            : () => lands.MarkStored(inserted.Select(land => land.LandId), deleted);
    }
}
