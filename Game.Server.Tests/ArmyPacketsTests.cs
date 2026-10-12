using Game.Server.Infrastructure;
using Game.Server.GameObjects;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class ArmyPacketsTests
{
    [Theory]
    [InlineData(1, 5, 1, 1, 5, 100, 20, 9, 4, 5, 200)]
    [InlineData(2, 8, 2, 1, 6, 110, 32, 16, 4, 9, 230)]
    [InlineData(3, 11, 3, 1, 7, 120, 44, 23, 4, 13, 260)]
    public void TheArcherMatchesTheCapturedNewAccountLevelByLevel(
        int grades, int power, int agility, int intellect, int physique, int captain, int phyAttack, int phyDefence, int magicAttack, int magicDefence, int live)
    {
        var hero = Packets().Hero(Archer(grades));

        Assert.Equal((power, agility, intellect, physique, captain), (hero.TotalPower, hero.TotalAgility, hero.TotalIntellect, hero.TotalPhysique, hero.TotalCaptain));
        Assert.Equal((phyAttack, phyDefence, magicAttack, magicDefence), (hero.TotalPhyAttack, hero.TotalPhyDefence, hero.TotalMagicAttack, hero.TotalMagicDefence));
        Assert.Equal((live, live, captain), (hero.TotalLive, hero.Hp, hero.TotalConatArmy));
        Assert.Equal((100, 10, 1), (hero.TotalForceHit, hero.TotalParry, hero.FightPos));
        Assert.Equal((hero.TotalPower, hero.TotalLive), (hero.BasePower, hero.BaseLive));
    }

    [Fact]
    public void TheEquipmentOfTheCaptureAddsItsAttributesAndRandomSkillsLikeTheOriginal()
    {
        var archer = Hero(pic: 2, grades: 6,
        [
            new PlayerItems.Item(1, 1012002, 4, 2, 0, 1, true, 70202),
            new PlayerItems.Item(2, 1042002, 4, 2, 2, 1, true, 70402),
            new PlayerItems.Item(3, 1070002, 4, 2, 4, 1, true, 70604),
            new PlayerItems.Item(4, 1070002, 1, 0, 0, 1, true, 70604),
        ]);

        var army = Packets().Serial(archer);
        var hero = army.SimpleHeroInfo;

        Assert.Equal((380, 20, 8, 1, 152, 10), (hero.Hp, hero.TotalPower, hero.TotalAgility, hero.TotalIntellect, hero.TotalCaptain, hero.TotalPhysique));
        Assert.Equal((113, 71, 4, 52, 100, 10, 152, 380), (hero.TotalPhyAttack, hero.TotalPhyDefence, hero.TotalMagicAttack, hero.TotalMagicDefence, hero.TotalForceHit, hero.TotalParry, hero.TotalConatArmy, hero.TotalLive));
        Assert.Equal((20, 6, 1, 150, 10), (hero.BasePower, hero.BaseAgility, hero.BaseIntellect, hero.BaseCaptain, hero.BasePhysique));
        Assert.Equal((80, 52, 4, 33, 152, 350), (hero.BasePhyAttack, hero.BasePhyDefence, hero.BaseMagicAttack, hero.BaseMagicDefence, hero.BaseConatArmy, hero.BaseLive));
        Assert.Equal(("/hunter_arms002", "/hunter_body023"), (army.Arm, army.Cloth));
    }

    [Theory]
    [InlineData(true, 15, 0)]
    [InlineData(false, 0, 15)]
    public void TheMilitaryTechnologiesRaiseTheSoldiersAndTheHero(bool percent, int effectPer, int effectData)
    {
        var archer = Hero(pic: 2, grades: 3, buildings:
        [
            new PlayerBuildings.Building(1, 142003, 0, 0),
            new PlayerBuildings.Building(2, 144502, 0, 0),
        ]);
        archer.Pawns.Recruit(101, 10101, 10, 1);
        archer.Pawns.PutInArmy(101, 10);
        var rules = TestRules.Default with { Technology = new GameRules.TechnologyRules(TestRules.Default.Technology.SoldierEffectsArePercent with { Value = percent }) };
        var packets = new ArmyPackets(TestTemplates.Catalog(), rules);

        var live = Assert.Single(packets.ArmyPawns(archer)).PawnLives[4];
        var hero = packets.Hero(archer);

        Assert.Equal((323, effectPer, effectData), (live.TempData, live.effectPer, live.effectData));
        Assert.Equal((260 + 40, 260), (hero.TotalLive, hero.BaseLive));
        Assert.Equal(percent ? 371 : 338, packets.SoldierLive(archer, TestTemplates.Pawns[0]));
    }

    [Fact]
    public void TheArmyCarriesTheHeroSkillsAndStandsNextToTheCastle()
    {
        var army = Packets().Serial(Archer(1));

        Assert.Equal((2, 2, 100000031, 25, 44, 2), (army.ArmyId, army.PlayerId, army.MapId, army.CurPosX, army.CurPosY, army.Type));
        Assert.Equal(("20711,20811,", "207,208,", 2), (army.SimpleHeroInfo.SkillScript, army.SimpleHeroInfo.FastKey, army.SimpleHeroInfo.TempateId));
        Assert.Equal(("", "", ""), (army.ConsortiaName, army.Arm, army.Cloth));
        Assert.Empty(army.ArmyPawns);
        Assert.Null(army.SimpleHeroInfo.Rune);
    }

    [Fact]
    public void TheWarriorAndTheSorcererGrowTheirOwnAttributes()
    {
        var warrior = Packets().Hero(Hero(pic: 1, grades: 2));
        var sorcerer = Packets().Hero(Hero(pic: 3, grades: 2));

        Assert.Equal((7, 2, 1, 7, 110), (warrior.TotalPower, warrior.TotalAgility, warrior.TotalIntellect, warrior.TotalPhysique, warrior.TotalCaptain));
        Assert.Equal((1, 2, 8, 6, 110), (sorcerer.TotalPower, sorcerer.TotalAgility, sorcerer.TotalIntellect, sorcerer.TotalPhysique, sorcerer.TotalCaptain));
        Assert.Equal((32, 16), (sorcerer.TotalMagicAttack, sorcerer.TotalMagicDefence));
    }

    private static ArmyPackets Packets() => new(TestTemplates.Catalog(), TestRules.Default);

    private static GamePlayer Archer(int grades) => Hero(pic: 2, grades);

    private static GamePlayer Hero(int pic, int grades, IEnumerable<PlayerItems.Item>? items = null, IEnumerable<PlayerBuildings.Building>? buildings = null)
    {
        var player = new GamePlayer(2);

        player.Add(new PlayerProfile("Novato", 1, pic, 1, pic, grades, 0, 0, 0, 0, 11000, new byte[255], 0));
        player.Add(new PlayerCastle(765960, "Novato", 100000031, 27, 46, 0, 1, 1, 500, 0, 0, 0, DateTime.UtcNow));
        player.Add(new PlayerBuildings(buildings ?? []));
        player.Add(new PlayerBuildQueue([]));
        player.Add(new PlayerQuests([]));
        player.Add(new PlayerPawns([]));
        player.Add(new PlayerLands([]));
        player.Add(new PlayerItems(items ?? []));

        return player;
    }

    [Fact]
    public void TheCastleTroopsAreTheFirstLevelOfEachTroopWhoseBuildingThePlayerHas()
    {
        var pawns = new ArmyPackets(TestTemplates.Catalog(), TestRules.Default).CastlePawns(TestPlayers.Heroi(new RecordingSession()));
        var lancer = Assert.Single(pawns.ArmyPawns);

        Assert.Equal((101, 10101, 0, 3, 0, 0), (lancer.SonType, lancer.TempateId, lancer.OwnPawns, lancer.FightPos, lancer.ArmyId, lancer.Sites));
        Assert.Equal([64, 50, 0, 40, 323, 64, 0], lancer.PawnLives.Select(life => life.TempData));
        Assert.False(lancer.ShouldSerializeId());
        Assert.Equal("", lancer.specialtempIds);
    }

    [Fact]
    public void ACastleWithoutBarracksHasNoTroops()
    {
        Assert.Empty(new ArmyPackets(TestTemplates.Catalog(), TestRules.Default).CastlePawns(TestPlayers.Novato(new RecordingSession())).ArmyPawns);
    }
}
