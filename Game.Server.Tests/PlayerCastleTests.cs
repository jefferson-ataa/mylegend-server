using Game.Server.GameObjects;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class PlayerCastleTests
{
    private static readonly DateTime Start = new(2026, 9, 20, 19, 32, 55, DateTimeKind.Utc);

    private static readonly PlayerBuildings CaptureBuildings = new([
        new PlayerBuildings.Building(5271, 40201, 0, 0),
        new PlayerBuildings.Building(5270, 120101, 900, 0),
        new PlayerBuildings.Building(5269, 90103, 0, 5),
    ]);

    [Fact]
    public void ProductionComesFromTheTownHallAndTheResidenceTemplates()
    {
        var castle = Castle(gold: 4848);

        castle.UpdateGold(TestTemplates.Catalog(), TestRules.Default.Gold, CaptureBuildings, Start);

        Assert.Equal((440, 10000, 900), (castle.GoldYield, castle.GoldMax, castle.MaxPopulation));
    }

    [Fact]
    public void TheRefineryAddsItsProductionToTheTownHalls()
    {
        var castle = Castle(gold: 4848);
        var withRefinery = new PlayerBuildings([.. CaptureBuildings.All, new PlayerBuildings.Building(5301, 10101, 0, 0)]);

        castle.UpdateGold(TestTemplates.Catalog(), TestRules.Default.Gold, withRefinery, Start);

        Assert.Equal(440 + 140, castle.GoldYield);
    }

    [Fact]
    public void TheGoldProductionTechnologyAddsSixtyPerLevelAndTheOthersNothing()
    {
        var castle = Castle(gold: 4848);
        var withTechnologies = new PlayerBuildings([
            .. CaptureBuildings.All,
            new PlayerBuildings.Building(5302, 130403, 0, 0),
            new PlayerBuildings.Building(5303, 130400, 0, 0),
        ]);

        castle.UpdateGold(TestTemplates.Catalog(), TestRules.Default.Gold, withTechnologies, Start);

        Assert.Equal(440 + 60 * 3, castle.GoldYield);
    }

    [Theory]
    [InlineData(true, 450000)]
    [InlineData(false, 10000)]
    public void TheDepotRaisesTheGoldLimitOnlyWhenTheRuleSaysSo(bool depotRaisesMax, int expected)
    {
        var castle = Castle(gold: 4848);
        var withDepot = new PlayerBuildings([.. CaptureBuildings.All, new PlayerBuildings.Building(5300, 30101, 0, 0)]);

        castle.UpdateGold(TestTemplates.Catalog(), TestRules.With(depotRaisesMax: depotRaisesMax).Gold, withDepot, Start);

        Assert.Equal(expected, castle.GoldMax);
    }

    [Fact]
    public void GoldAccruesWholeUnitsAndKeepsTheFractionForLater()
    {
        var templates = TestTemplates.Catalog();
        var steps = Castle(gold: 4848);
        var once = Castle(gold: 4848);

        for (var second = 1; second <= 90; second++)
        {
            steps.UpdateGold(templates, TestRules.Default.Gold, CaptureBuildings, Start.AddSeconds(second));
        }

        once.UpdateGold(templates, TestRules.Default.Gold, CaptureBuildings, Start.AddSeconds(90));

        Assert.Equal(4848 + 11, steps.Gold);
        Assert.Equal(once.Gold, steps.Gold);
    }

    [Fact]
    public void GoldStopsAtTheLimitAndDoesNotBankTimeWhileFull()
    {
        var templates = TestTemplates.Catalog();
        var castle = Castle(gold: 9999);

        castle.UpdateGold(templates, TestRules.Default.Gold, CaptureBuildings, Start.AddHours(1));
        castle.UpdateGold(templates, TestRules.Default.Gold, CaptureBuildings, Start.AddHours(2));

        Assert.Equal(10000, castle.Gold);
        Assert.Equal(Start.AddHours(2), castle.GoldAccruedAt);

        Assert.True(castle.TrySpend(440, 0));
        castle.UpdateGold(templates, TestRules.Default.Gold, CaptureBuildings, Start.AddHours(2).AddMinutes(30));

        Assert.Equal(10000 - 440 + 220, castle.Gold);
    }

    [Fact]
    public void SpendingMoreThanTheCastleHasChangesNothing()
    {
        var castle = Castle(gold: 100);

        Assert.False(castle.TrySpend(101, 0));
        Assert.False(castle.TrySpend(0, 1001));
        Assert.False(castle.IsDirty);
        Assert.Equal((100, 1000), (castle.Gold, castle.Crystals));
    }

    private static PlayerCastle Castle(int gold) =>
        new(1, "Heroi", 100000031, 26, 46, 0, 1, 1, 500, 0, gold, 1000, Start);
}
