using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Players.Storage;

namespace Game.Server.Players.Buildings;

[PlayerSaver(Order = 20)]
public sealed class BuildingsSaver(UserDbContext database) : IPlayerSaver<PlayerBuildings>
{
    public Action? Stage(int playerId, PlayerBuildings buildings)
    {
        foreach (var building in buildings.All)
        {
            database.Attach(new Building
                {
                    Id = building.Id,
                    TemplateId = building.TemplateId,
                    Property1 = building.Property1,
                    Property2 = building.Property2,
                })
                .Modified(nameof(Building.TemplateId), nameof(Building.Property1), nameof(Building.Property2));
        }

        return null;
    }
}
