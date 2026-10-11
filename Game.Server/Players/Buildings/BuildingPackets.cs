using com.road.yishi.proto.building;
using Game.Server.Packets.Sending;

namespace Game.Server.Players.Buildings;

public static class BuildingPackets
{
    public static BuildingInfoListMsg Loaded(GamePlayer player)
    {
        var message = new BuildingInfoListMsg { Result = true };

        message.Buildings.AddRange(player.Buildings.All.Select(building => ProtoPresence.MarkAll(Info(player, building))));

        return message;
    }

    public static BuildingInfoListMsg Changed(GamePlayer player, params IEnumerable<PlayerBuildings.Building> buildings)
    {
        var message = new BuildingInfoListMsg { Result = true };

        message.Buildings.AddRange(buildings.Select(building => Info(player, building)));

        return message;
    }

    private static BuildingInfoMsg Info(GamePlayer player, PlayerBuildings.Building building) =>
        new()
        {
            UserId = player.PlayerId,
            BuildingId = building.Id,
            TemplateId = building.TemplateId,
            SonType = building.SonType,
            Propterty1 = building.Property1,
            Propterty2 = building.Property2,
        };
}
