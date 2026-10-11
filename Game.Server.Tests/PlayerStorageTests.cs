using Game.Server.Players.Storage;
using Game.Server.Tests.Fixtures;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class PlayerStorageTests
{
    [Fact]
    public async Task LoadsEveryComponentInOrder()
    {
        await using var services = TestServices.Create();
        var (loads, _) = Pipelines(services, StorageFixtures.Valid);

        var player = await loads.LoadAsync(7, CancellationToken.None);

        Assert.NotNull(player);
        Assert.Equal(7, player.Get<FixtureStats>().Value);
        Assert.NotNull(player.Get<FixtureBag>());
        Assert.Equal(["load bag 7", "load stats 7"], Log(services).Entries);
    }

    [Fact]
    public async Task ReturnsNullWhenAComponentIsMissing()
    {
        await using var services = TestServices.Create();
        var (loads, _) = Pipelines(services, StorageFixtures.Valid);

        Assert.Null(await loads.LoadAsync(FixtureStatsLoader.MissingPlayerId, CancellationToken.None));
    }

    [Fact]
    public async Task SavesOnlyDirtyComponentsAndMarksThemSaved()
    {
        await using var services = TestServices.Create();
        var (loads, saves) = Pipelines(services, StorageFixtures.Valid);
        var player = (await loads.LoadAsync(7, CancellationToken.None))!;

        Assert.True(await saves.SaveAsync(player, CancellationToken.None));
        Assert.Equal(0, Log(services).Count("save"));

        player.Get<FixtureStats>().Set(42);

        Assert.True(await saves.SaveAsync(player, CancellationToken.None));
        Assert.Equal(["save stats 7=42"], Log(services).Entries.Where(entry => entry.StartsWith("save")));
        Assert.False(player.Get<FixtureStats>().IsDirty);
    }

    [Fact]
    public async Task AFailedSaveKeepsTheComponentDirty()
    {
        await using var services = TestServices.Create();
        var (loads, saves) = Pipelines(services, StorageFixtures.Valid);
        var player = (await loads.LoadAsync(7, CancellationToken.None))!;
        var stats = player.Get<FixtureStats>();

        stats.Set(1);
        stats.FailNextSave = true;

        Assert.False(await saves.SaveAsync(player, CancellationToken.None));
        Assert.True(stats.IsDirty);

        Assert.True(await saves.SaveAsync(player, CancellationToken.None));
        Assert.False(stats.IsDirty);
    }

    [Fact]
    public async Task AChangeMadeWhileSavingIsNotLost()
    {
        await using var services = TestServices.Create();
        var (loads, saves) = Pipelines(services, StorageFixtures.Valid);
        var player = (await loads.LoadAsync(7, CancellationToken.None))!;
        var stats = player.Get<FixtureStats>();

        stats.Set(1);
        stats.WhileSaving = () => stats.Set(2);

        Assert.True(await saves.SaveAsync(player, CancellationToken.None));
        Assert.True(stats.IsDirty);
    }

    [Fact]
    public void RejectsTwoLoadersForTheSameComponent()
    {
        using var services = TestServices.Create();

        var exception = Assert.Throws<InvalidOperationException>(
            () => Pipelines(services, [.. StorageFixtures.Valid, typeof(SecondStatsLoader)]));

        Assert.Contains(nameof(FixtureStats), exception.Message);
    }

    [Fact]
    public void RejectsAComponentWithALoaderButNoSaver()
    {
        using var services = TestServices.Create();

        var exception = Assert.Throws<InvalidOperationException>(
            () => Pipelines(services, [.. StorageFixtures.Valid, typeof(OrphanLoader)]));

        Assert.Contains(nameof(OrphanComponent), exception.Message);
    }

    [Fact]
    public void RejectsAComponentWithASaverButNoLoader()
    {
        using var services = TestServices.Create();

        var exception = Assert.Throws<InvalidOperationException>(
            () => Pipelines(services, [.. StorageFixtures.Valid, typeof(OrphanSaver)]));

        Assert.Contains(nameof(OrphanComponent), exception.Message);
    }

    [Fact]
    public void TheServerAssemblyPairsEveryLoaderWithASaver()
    {
        using var services = TestServices.Create();

        var (loads, _) = Pipelines(services, typeof(PlayerLoadPipeline).Assembly.GetTypes());

        Assert.Equal(4, loads.Components.Count);
    }

    private static StorageLog Log(IServiceProvider services) => services.GetRequiredService<StorageLog>();

    private static (PlayerLoadPipeline Loads, PlayerSavePipeline Saves) Pipelines(IServiceProvider services, IEnumerable<Type> types)
    {
        var scopeFactory = services.GetRequiredService<IServiceScopeFactory>();
        var candidateTypes = types.ToArray();
        var loads = new PlayerLoadPipeline(scopeFactory, NullLogger<PlayerLoadPipeline>.Instance, candidateTypes);

        return (loads, new PlayerSavePipeline(scopeFactory, loads, NullLogger<PlayerSavePipeline>.Instance, candidateTypes));
    }
}
