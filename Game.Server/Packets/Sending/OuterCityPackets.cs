using System.Globalization;
using com.road.yishi.proto.army;
using com.road.yishi.proto.building;
using com.road.yishi.proto.castle;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public static class OuterCityPackets
{
    private const string CreateDateFormat = "yyyy-MM-dd HH:mm:ss";
    private const int FreeLand = 1;

    public static string CreateDate(TimeProvider clock) =>
        clock.GetLocalNow().DateTime.ToString(CreateDateFormat, CultureInfo.InvariantCulture);

    public static CastleYieldMsg Lands(GamePlayer player, OuterCityLands lands, TemplateCatalog templates, GameRules.OuterCityRules rules)
    {
        var castle = player.Castle;
        var yields = new CastleYieldMsg
        {
            GoldYield = castle.GoldYield,
            GoldWildLandYield = 0,
            GoldTechnology = 0,
            GoldWonder = 0,
            GoldTotalCount = castle.GoldYield,
        };

        foreach (var occupied in player.Lands.All)
        {
            if (lands.All.FirstOrDefault(land => land.Id == occupied.LandId) is not { } land)
            {
                continue;
            }

            var template = templates.Get<MapPhysicsTempInfo>(land.TemplateId);

            yields.WildYields.Add(new CastleYieldMsg.WildYieldMsg
            {
                WildPoxName = $"({land.PosX},{land.PosY})",
                WildPox = Position(land),
                WildGrade = template.Grades,
                WildName = string.Format(CultureInfo.InvariantCulture, rules.LandNameFormat.Value, template.MapPhysicsTempName, template.Grades),
                WildYield = template.Property4,
                WildRefreshTime = template.RefreshTime,
                MapId = land.MapId,
                CreateTime = occupied.OccupiedAt.ToLocalTime().ToString(CreateDateFormat, CultureInfo.InvariantCulture),
            });
        }

        return yields;
    }

    public static GiveupWildLandMsg GivenUp(OuterCityLands.Land land) => new() { WildLandPos = Position(land) };

    public static string Position(OuterCityLands.Land land) => $"{land.PosX},{land.PosY}";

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
