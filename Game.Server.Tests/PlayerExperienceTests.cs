using com.road.yishi.proto.player;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class PlayerExperienceTests
{
    [Theory]
    [InlineData(1, 0, 3000, 2, 0, 1)]
    [InlineData(1, 0, 2999, 1, 2999, 0)]
    [InlineData(1, 0, 12500, 4, 500, 3)]
    [InlineData(7, 966, 8034, 8, 0, 1)]
    public void ExperienceFillsTheLevelsOfTheTypeThreeTable(int grades, int gp, int earned, int newGrades, int newGp, int gained)
    {
        var profile = Profile(grades, gp);

        Assert.Equal(gained, profile.GainExperience(TestTemplates.Catalog(), earned, discardAtMaxLevel: true));
        Assert.Equal((newGrades, newGp), (profile.Grades, profile.Gp));
        Assert.Equal(gained > 0 || newGp != gp, profile.IsDirty);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 5000)]
    public void AtTheLastLevelTheExperienceIsDroppedOrKept(bool discard, int gp)
    {
        var profile = Profile(10, 0);

        Assert.Equal(0, profile.GainExperience(TestTemplates.Catalog(), 5000, discard));
        Assert.Equal((10, gp), (profile.Grades, profile.Gp));
    }

    [Fact]
    public void TheTotalMatchesTheCapturedAccount()
    {
        Assert.Equal(33966, Profile(7, 966).TotalGp(TestTemplates.Catalog()));
    }

    [Fact]
    public void TheExperienceUpdateCarriesOnlyTheLevelFields()
    {
        var player = TestPlayers.Heroi(new RecordingSession());

        var message = new PlayerPackets(TestTemplates.Catalog()).Experience(player);

        Assert.Equal((1, 7, 966, 33966L, 0), (message.PlayerId, message.Grades, message.Gp, message.totalGp, message.storeGrade));
        Assert.False(message.ShouldSerializeNickName());
        Assert.False(message.ShouldSerializeQuestSite());
        Assert.False(message.ShouldSerializeGpOrder());
    }

    private static Game.Server.GameObjects.PlayerProfile Profile(int grades, int gp) =>
        new("Heroi", 1, 2, 1, 2, grades, gp, 0, 0, 0, 25500, new byte[255], 0);
}
