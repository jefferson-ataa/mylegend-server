using System.Net;
using Game.Server.Infrastructure;
using Game.Server.Tests.Fixtures;
using Game.Server.Tests.TestSupport;
using Game.Server.World;
using Microsoft.Extensions.DependencyInjection;

namespace Game.Server.Tests;

public class WorldSaveTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    [Fact]
    public async Task SavesAPlayerOnlyWhenItsIntervalIsDue()
    {
        await using var services = TestServices.Create();
        var clock = new ManualClock(new DateTimeOffset(2026, 10, 11, 12, 0, 0, TimeSpan.Zero));
        var world = World(services, clock);

        var player = (await world.LoginAsync(7, new RecordingSession(), CancellationToken.None))!;
        player.Get<FixtureStats>().Set(1);

        clock.Advance(Interval - TimeSpan.FromSeconds(1));
        await world.SaveDueAsync(CancellationToken.None);

        Assert.Equal(0, Log(services).Count("save stats"));

        clock.Advance(TimeSpan.FromSeconds(1));
        await world.SaveDueAsync(CancellationToken.None);

        Assert.Equal(1, Log(services).Count("save stats"));
        Assert.False(player.Get<FixtureStats>().IsDirty);

        player.Get<FixtureStats>().Set(2);
        clock.Advance(TimeSpan.FromMinutes(1));
        await world.SaveDueAsync(CancellationToken.None);

        Assert.Equal(1, Log(services).Count("save stats"));
    }

    [Fact]
    public async Task PlayersAreStaggeredByTheirLoginTime()
    {
        await using var services = TestServices.Create();
        var clock = new ManualClock(new DateTimeOffset(2026, 10, 11, 12, 0, 0, TimeSpan.Zero));
        var world = World(services, clock);

        var first = (await world.LoginAsync(7, new RecordingSession(), CancellationToken.None))!;
        clock.Advance(TimeSpan.FromMinutes(2));
        var second = (await world.LoginAsync(8, new RecordingSession(), CancellationToken.None))!;

        first.Get<FixtureStats>().Set(1);
        second.Get<FixtureStats>().Set(1);

        clock.Advance(TimeSpan.FromMinutes(3));
        await world.SaveDueAsync(CancellationToken.None);

        Assert.Equal(["save stats 7=1"], Log(services).Entries.Where(entry => entry.StartsWith("save stats")));
    }

    [Fact]
    public async Task APlayerLeftInMemoryByAFailedLogoutIsSavedAndUnloadedLater()
    {
        await using var services = TestServices.Create();
        var clock = new ManualClock(new DateTimeOffset(2026, 10, 11, 12, 0, 0, TimeSpan.Zero));
        var world = World(services, clock);
        var session = new RecordingSession();

        var player = (await world.LoginAsync(7, session, CancellationToken.None))!;
        var stats = player.Get<FixtureStats>();
        stats.Set(3);
        stats.FailNextSave = true;

        await world.LogoutAsync(player, session, CancellationToken.None);
        Assert.Same(player, world.Find(7));

        clock.Advance(Interval);
        Assert.Equal(0, await world.SaveDueAsync(CancellationToken.None));

        Assert.Null(world.Find(7));
        Assert.Contains("save stats 7=3", Log(services).Entries);
    }

    [Fact]
    public async Task SaveAllSavesEveryoneAndReportsFailures()
    {
        await using var services = TestServices.Create();
        var world = World(services, new ManualClock(DateTimeOffset.UtcNow));

        var first = (await world.LoginAsync(7, new RecordingSession(), CancellationToken.None))!;
        var second = (await world.LoginAsync(8, new RecordingSession(), CancellationToken.None))!;

        first.Get<FixtureStats>().Set(1);
        second.Get<FixtureStats>().Set(1);
        second.Get<FixtureStats>().FailNextSave = true;

        Assert.Equal(1, await world.SaveAllAsync(CancellationToken.None));
        Assert.False(first.Get<FixtureStats>().IsDirty);
        Assert.True(second.Get<FixtureStats>().IsDirty);
        Assert.Equal(2, world.Players.Count);
    }

    private static WorldManager World(IServiceProvider services, TimeProvider clock) =>
        TestServices.CreateWorld(
            services,
            StorageFixtures.Valid,
            new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null, saveInterval: Interval),
            clock);

    private static StorageLog Log(IServiceProvider services) => services.GetRequiredService<StorageLog>();
}
