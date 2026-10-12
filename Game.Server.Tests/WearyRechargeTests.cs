using Game.Server.GameObjects;

namespace Game.Server.Tests;

public class WearyRechargeTests
{
    private static readonly DateTime LastNight = new(2026, 10, 11, 23, 0, 15);

    [Theory]
    [InlineData(80, "2026-10-12 04:59:59", 80)]
    [InlineData(80, "2026-10-12 05:00:00", 180)]
    [InlineData(150, "2026-10-12 12:00:00", 200)]
    [InlineData(0, "2026-10-14 06:00:00", 200)]
    [InlineData(0, "2026-10-13 06:00:00", 200)]
    [InlineData(250, "2026-10-12 06:00:00", 250)]
    public void EachFiveOClockAddsAHundredUpToTwoHundred(int weary, string now, int expected)
    {
        var profile = Profile(weary);

        profile.RechargeWeary(DateTime.Parse(now, System.Globalization.CultureInfo.InvariantCulture), 5, 100, 200);

        Assert.Equal(expected, profile.Weary);
    }

    [Fact]
    public void ARechargeIsCountedOnlyOnce()
    {
        var profile = Profile(0);
        var morning = new DateTime(2026, 10, 12, 6, 0, 0);

        Assert.Equal(100, profile.RechargeWeary(morning, 5, 100, 200));
        Assert.Equal(0, profile.RechargeWeary(morning.AddHours(10), 5, 100, 200));
        Assert.Equal(100, profile.RechargeWeary(morning.AddDays(1), 5, 100, 200));
        Assert.True(profile.IsDirty);
    }

    private static PlayerProfile Profile(int weary) =>
        new("Heroi", 1, 2, 1, 2, 7, 0, 0, 0, 2, 25500, new byte[255], 0, weary: weary, wearyRechargedAt: LastNight);
}
