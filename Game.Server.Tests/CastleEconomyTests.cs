using Game.Server.Players.Buildings;
using Game.Server.Players.Castle;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class CastleEconomyTests
{
    private static readonly DateTime Start = new(2026, 9, 20, 19, 32, 55, DateTimeKind.Utc);

    [Fact]
    public void ProductionComesFromTheTownHallAndTheResidenceTemplates()
    {
        var economy = new CastleEconomy(TestTemplates.Catalog(), TimeProvider.System);

        var production = economy.Measure(new PlayerBuildings([
            new PlayerBuildings.Building(5271, 40201, 0, 0),
            new PlayerBuildings.Building(5270, 120101, 900, 0),
            new PlayerBuildings.Building(5269, 90103, 0, 5),
        ]));

        Assert.Equal(new CastleEconomy.Production(440, CastleEconomy.BaseGoldMax, 900), production);
    }

    [Fact]
    public void GoldAccruesWholeUnitsAndKeepsTheFractionForLater()
    {
        var steps = Castle(gold: 4848);
        var once = Castle(gold: 4848);

        for (var second = 1; second <= 90; second++)
        {
            steps.AccrueGold(Start.AddSeconds(second), 440, 10000);
        }

        once.AccrueGold(Start.AddSeconds(90), 440, 10000);

        Assert.Equal(4848 + 11, steps.Gold);
        Assert.Equal(once.Gold, steps.Gold);
    }

    [Fact]
    public void GoldStopsAtTheLimitAndDoesNotBankTimeWhileFull()
    {
        var castle = Castle(gold: 9999);

        castle.AccrueGold(Start.AddHours(1), 440, 10000);
        castle.AccrueGold(Start.AddHours(2), 440, 10000);

        Assert.Equal(10000, castle.Gold);
        Assert.Equal(Start.AddHours(2), castle.GoldAccruedAt);

        Assert.True(castle.TrySpend(440, 0));
        castle.AccrueGold(Start.AddHours(2).AddMinutes(30), 440, 10000);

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
