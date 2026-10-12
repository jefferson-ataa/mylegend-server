using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Infrastructure;
using Game.Server.Enums;

namespace Game.Server.GameObjects;

public sealed class PlayerCastle(
    int castleId,
    string name,
    int mapId,
    int posX,
    int posY,
    int templateId,
    int type,
    int state,
    int leftEnergy,
    int vipType,
    int gold,
    int crystals,
    DateTime goldAccruedAt) : PlayerComponent
{
    public int CastleId { get; } = castleId;

    public string Name { get; } = name;

    public int MapId { get; } = mapId;

    public int PosX { get; } = posX;

    public int PosY { get; } = posY;

    public int TemplateId { get; } = templateId;

    public int Type { get; } = type;

    public int State { get; } = state;

    public int LeftEnergy { get; private set; } = leftEnergy;

    public int VipType { get; } = vipType;

    public int Gold { get; private set; } = gold;

    public int Crystals { get; private set; } = crystals;

    public DateTime GoldAccruedAt { get; private set; } = goldAccruedAt;

    public int GoldYield { get; private set; }

    public int GoldMax { get; private set; }

    public int MaxPopulation { get; private set; }

    public void SetLeftEnergy(int leftEnergy)
    {
        if (LeftEnergy == leftEnergy)
        {
            return;
        }

        LeftEnergy = leftEnergy;
        Changed();
    }

    public void UpdateGold(TemplateCatalog templates, GameRules.GoldRules rules, PlayerBuildings buildings, DateTime utcNow)
    {
        MeasureProduction(templates, rules, buildings);
        AccrueGold(utcNow);
    }

    public void RestartGoldAccrual(DateTime utcNow)
    {
        if (GoldAccruedAt == utcNow)
        {
            return;
        }

        GoldAccruedAt = utcNow;
        Changed();
    }

    public void Earn(int gold, int crystals, bool goldCappedByMax)
    {
        if (gold < 0 || crystals < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(gold), "Earnings cannot be negative");
        }

        var newGold = goldCappedByMax ? Math.Max(Gold, Math.Min(GoldMax, Gold + gold)) : Gold + gold;

        if (newGold == Gold && crystals == 0)
        {
            return;
        }

        Gold = newGold;
        Crystals += crystals;
        Changed();
    }

    public bool TrySpend(int gold, int crystals)
    {
        if (gold < 0 || crystals < 0 || Gold < gold || Crystals < crystals)
        {
            return false;
        }

        if (gold == 0 && crystals == 0)
        {
            return true;
        }

        Gold -= gold;
        Crystals -= crystals;
        Changed();

        return true;
    }

    private void MeasureProduction(TemplateCatalog templates, GameRules.GoldRules rules, PlayerBuildings buildings)
    {
        GoldYield = 0;
        GoldMax = rules.BaseMax.Value;
        MaxPopulation = 0;

        foreach (var building in buildings.All)
        {
            if (templates.Find<BuildingTempInfo>(building.TemplateId) is not { } template)
            {
                continue;
            }

            if ((BuildingMasterType)template.MasterType is BuildingMasterType.InternalTechnology or BuildingMasterType.MilitaryTechnology)
            {
                if (template.BuildingGrade > 0
                    && templates.Find<EffectTempInfo>(template.Property1) is { PropertyType1: (int)EffectPropertyType.GoldProduction or (int)EffectPropertyType.AdvancedGoldProduction } effect)
                {
                    GoldYield += effect.Property1 * template.BuildingGrade;
                }

                continue;
            }

            switch ((BuildingType)building.SonType)
            {
                case BuildingType.TownHall or BuildingType.Refinery:
                    GoldYield += template.Property1;
                    break;
                case BuildingType.Depot when rules.DepotRaisesMax.Value:
                    GoldMax = Math.Max(GoldMax, template.Property2);
                    break;
                case BuildingType.Residence:
                    MaxPopulation += template.Property2;
                    break;
            }
        }
    }

    private void AccrueGold(DateTime utcNow)
    {
        if (utcNow <= GoldAccruedAt)
        {
            return;
        }

        if (GoldYield <= 0 || Gold >= GoldMax)
        {
            GoldAccruedAt = utcNow;
            Changed();
            return;
        }

        var earned = (long)((Int128)(utcNow - GoldAccruedAt).Ticks * GoldYield / TimeSpan.TicksPerHour);

        if (earned == 0)
        {
            return;
        }

        if (Gold + earned >= GoldMax)
        {
            Gold = GoldMax;
            GoldAccruedAt = utcNow;
        }
        else
        {
            Gold += (int)earned;
            GoldAccruedAt += TimeSpan.FromTicks((long)((Int128)earned * TimeSpan.TicksPerHour / GoldYield));
        }

        Changed();
    }
}
