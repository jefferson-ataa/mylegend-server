using System.Globalization;
using com.road.yishi.proto.army;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public static class OuterCityPackets
{
    private const string CreateDateFormat = "yyyy-MM-dd HH:mm:ss";
    private const int FreeLand = 1;

    public static string CreateDate(TimeProvider clock) =>
        clock.GetLocalNow().DateTime.ToString(CreateDateFormat, CultureInfo.InvariantCulture);

    public static WildLandMsg WildLand(OuterCityLands.Land land, string createDate, GamePlayer? occupant = null)
    {
        var wildLand = new WildLandMsg
        {
            Id = land.Id,
            MapId = land.MapId,
            PosX = land.PosX,
            PosY = land.PosY,
            TemplateId = land.TemplateId,
            Type = land.Type,
            OccupyPlayerId = occupant?.PlayerId ?? 0,
            Level = land.Level,
            RefreshTime = land.RefreshTime,
            State = FreeLand,
            CreateDate = createDate,
            FightCapaity = land.FightCapacity,
            BossType = 0,
            Size = 0,
        };

        if (occupant is not null)
        {
            wildLand.OccupyPlayerName = occupant.Profile.NickName;
            wildLand.FightCapaity = 0;
        }

        wildLand.ArmyPawns.Add(new ArmyPawnInfoMsg
        {
            Id = land.Guard.Id,
            ArmyId = land.Guard.ArmyId,
            TempateId = land.Guard.TemplateId,
            OwnPawns = land.Guard.Count,
        });

        return wildLand;
    }
}
