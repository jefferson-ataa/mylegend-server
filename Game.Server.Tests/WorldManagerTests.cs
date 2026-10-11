using com.road.yishi.proto.gateway;
using Game.Server.Packets;
using Game.Server.Tests.Fixtures;
using Game.Server.Tests.TestSupport;
using Game.Server.World;
using Microsoft.Extensions.DependencyInjection;

namespace Game.Server.Tests;

public class WorldManagerTests
{
    [Fact]
    public async Task LoadsThePlayerOnTheFirstLogin()
    {
        await using var services = TestServices.Create();
        var world = TestServices.CreateWorld(services, StorageFixtures.Valid);
        var session = new RecordingSession();

        var player = await world.LoginAsync(7, session, CancellationToken.None);

        Assert.NotNull(player);
        Assert.Same(session, player.Session);
        Assert.Same(player, world.Find(7));
    }

    [Fact]
    public async Task ADuplicateLoginReusesThePlayerInMemoryAndKicksTheOldSession()
    {
        await using var services = TestServices.Create();
        var world = TestServices.CreateWorld(services, StorageFixtures.Valid);
        var first = new RecordingSession();
        var second = new RecordingSession();

        var original = await world.LoginAsync(7, first, CancellationToken.None);
        original!.Get<FixtureStats>().Set(99);

        var again = await world.LoginAsync(7, second, CancellationToken.None);

        Assert.Same(original, again);
        Assert.Same(second, again!.Session);
        Assert.Equal(99, again.Get<FixtureStats>().Value);
        Assert.Equal(1, services.GetRequiredService<StorageLog>().Count("load stats"));

        Assert.True(first.Disconnected);
        var (opcode, message) = Assert.Single(first.Sent);
        Assert.Equal(Opcode.LoginOther, opcode);
        Assert.Equal(WorldManager.LoginOtherMessage, Assert.IsType<GatewayMsg>(message).NotifyMsg);
        Assert.False(second.Disconnected);
    }

    [Fact]
    public async Task TheReplacedSessionLoggingOutDoesNotUnloadThePlayer()
    {
        await using var services = TestServices.Create();
        var world = TestServices.CreateWorld(services, StorageFixtures.Valid);
        var first = new RecordingSession();
        var second = new RecordingSession();

        var player = (await world.LoginAsync(7, first, CancellationToken.None))!;
        await world.LoginAsync(7, second, CancellationToken.None);

        await world.LogoutAsync(player, first, CancellationToken.None);

        Assert.Same(player, world.Find(7));
        Assert.Same(second, player.Session);
    }

    [Fact]
    public async Task LogoutSavesAndUnloadsThePlayer()
    {
        await using var services = TestServices.Create();
        var world = TestServices.CreateWorld(services, StorageFixtures.Valid);
        var session = new RecordingSession();

        var player = (await world.LoginAsync(7, session, CancellationToken.None))!;
        player.Get<FixtureStats>().Set(5);

        await world.LogoutAsync(player, session, CancellationToken.None);

        Assert.Null(world.Find(7));
        Assert.Null(player.Session);
        Assert.Contains("save stats 7=5", services.GetRequiredService<StorageLog>().Entries);
    }

    [Fact]
    public async Task APlayerThatFailedToSaveStaysInMemoryAndIsReusedOnTheNextLogin()
    {
        await using var services = TestServices.Create();
        var world = TestServices.CreateWorld(services, StorageFixtures.Valid);
        var session = new RecordingSession();

        var player = (await world.LoginAsync(7, session, CancellationToken.None))!;
        var stats = player.Get<FixtureStats>();
        stats.Set(5);
        stats.FailNextSave = true;

        await world.LogoutAsync(player, session, CancellationToken.None);

        Assert.Same(player, world.Find(7));
        Assert.True(stats.IsDirty);

        var again = await world.LoginAsync(7, new RecordingSession(), CancellationToken.None);

        Assert.Same(player, again);
        Assert.Equal(5, again!.Get<FixtureStats>().Value);
    }

    [Fact]
    public async Task AnUnknownPlayerCannotLogIn()
    {
        await using var services = TestServices.Create();
        var world = TestServices.CreateWorld(services, StorageFixtures.Valid);

        Assert.Null(await world.LoginAsync(FixtureStatsLoader.MissingPlayerId, new RecordingSession(), CancellationToken.None));
        Assert.Null(world.Find(FixtureStatsLoader.MissingPlayerId));
    }

    [Fact]
    public async Task ConcurrentLoginsOfTheSamePlayerLoadItOnce()
    {
        await using var services = TestServices.Create();
        var world = TestServices.CreateWorld(services, StorageFixtures.Valid);

        var players = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => world.LoginAsync(7, new RecordingSession(), CancellationToken.None)));

        Assert.All(players, player => Assert.Same(players[0], player));
        Assert.Equal(1, services.GetRequiredService<StorageLog>().Count("load stats"));
    }
}
