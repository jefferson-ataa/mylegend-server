using Game.Server.Infrastructure;

namespace Game.Server.Tests;

public class OuterCityLandsTests
{
    private static readonly OuterCityLands Lands = OuterCityLands.LoadDefault();

    [Theory]
    [InlineData(853876, 6504)]
    [InlineData(853877, 6505)]
    [InlineData(853875, 6505)]
    public void TheMinesOfACapturedTemplateHaveItsBattle(int landId, int guard)
    {
        var battle = Lands.BattleOf(Lands.All.Single(land => land.Id == landId));

        Assert.NotNull(battle);
        Assert.Equal((1, 100, 4, 296), (battle.BattleType, battle.MapTempId, battle.BattleScene, battle.OverFrame));
        Assert.Equal([1, 2], battle.ArmyLivingIds!);
        Assert.Equal([3, 9], battle.ArmyPositions!);
        Assert.Equal(guard, Assert.Single(battle.Soldiers!).TempId);
        Assert.Equal(5, battle.Orders!.Count);
    }

    [Fact]
    public void TheMineOfAnUncapturedTemplateHasNoBattle()
    {
        Assert.Null(Lands.BattleOf(Lands.All.Single(land => land.Id == 853874)));
    }
}
