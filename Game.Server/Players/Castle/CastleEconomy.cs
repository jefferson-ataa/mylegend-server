using com.road.yishi.proto.castle;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Players.Buildings;

namespace Game.Server.Players.Castle;

public sealed class CastleEconomy(TemplateCatalog templates, TimeProvider clock)
{
    public const int BaseGoldMax = 10000;

    public Production Measure(PlayerBuildings buildings)
    {
        var goldYield = 0;
        var goldMax = BaseGoldMax;
        var maxPopulation = 0;

        foreach (var building in buildings.All)
        {
            if (templates.Find<BuildingTempInfo>(building.TemplateId) is not { } template)
            {
                continue;
            }

            switch (building.SonType)
            {
                case BuildingType.TownHall or BuildingType.Refinery:
                    goldYield += template.Property1;
                    break;
                case BuildingType.Depot:
                    goldMax = Math.Max(goldMax, template.Property2);
                    break;
                case BuildingType.Residence:
                    maxPopulation += template.Property2;
                    break;
            }
        }

        return new Production(goldYield, goldMax, maxPopulation);
    }

    public Production Accrue(GamePlayer player)
    {
        var production = Measure(player.Buildings);

        player.Castle.AccrueGold(clock.GetUtcNow().UtcDateTime, production.GoldYield, production.GoldMax);

        return production;
    }

    public static CastleYieldMsg YieldMessage(PlayerCastle castle, Production production) =>
        new()
        {
            GoldYield = production.GoldYield,
            GoldTotalCount = castle.Gold,
            GoldMax = production.GoldMax,
            CurPopulation = 0,
            MaxPopulation = production.MaxPopulation,
            CrystalsCount = castle.Crystals,
        };

    public sealed record Production(int GoldYield, int GoldMax, int MaxPopulation);
}
