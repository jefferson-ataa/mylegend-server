using System.Collections.Concurrent;
using Game.Server.GameObjects;
using Game.Server.Storage;

namespace Game.Server.Tests.Fixtures;

internal sealed class StorageLog
{
    public ConcurrentQueue<string> Entries { get; } = new();

    public int Count(string prefix) => Entries.Count(entry => entry.StartsWith(prefix, StringComparison.Ordinal));
}

internal sealed class FixtureStats(int value) : PlayerComponent
{
    public int Value { get; private set; } = value;

    public bool FailNextSave { get; set; }

    public Action? WhileSaving { get; set; }

    public void Set(int value)
    {
        Value = value;
        Changed();
    }
}

internal sealed class FixtureBag : PlayerComponent;

internal sealed class OrphanComponent : PlayerComponent;

[PlayerLoader(Order = 10)]
internal sealed class FixtureStatsLoader(StorageLog log) : IPlayerLoader<FixtureStats>
{
    public const int MissingPlayerId = 404;

    public async ValueTask<FixtureStats?> LoadAsync(int playerId, CancellationToken cancellationToken)
    {
        log.Entries.Enqueue($"load stats {playerId}");
        await Task.Delay(20, cancellationToken);

        return playerId == MissingPlayerId ? null : new FixtureStats(playerId);
    }
}

[PlayerLoader(Order = 0)]
internal sealed class FixtureBagLoader(StorageLog log) : IPlayerLoader<FixtureBag>
{
    public ValueTask<FixtureBag?> LoadAsync(int playerId, CancellationToken cancellationToken)
    {
        log.Entries.Enqueue($"load bag {playerId}");

        return ValueTask.FromResult<FixtureBag?>(new FixtureBag());
    }
}

[PlayerSaver(Order = 10)]
internal sealed class FixtureStatsSaver(StorageLog log) : IPlayerSaver<FixtureStats>
{
    public Action? Stage(int playerId, FixtureStats stats)
    {
        if (stats.FailNextSave)
        {
            stats.FailNextSave = false;
            throw new InvalidOperationException("Save failure on purpose");
        }

        log.Entries.Enqueue($"save stats {playerId}={stats.Value}");

        return stats.WhileSaving;
    }
}

[PlayerSaver(Order = 0)]
internal sealed class FixtureBagSaver(StorageLog log) : IPlayerSaver<FixtureBag>
{
    public Action? Stage(int playerId, FixtureBag bag)
    {
        log.Entries.Enqueue($"save bag {playerId}");

        return null;
    }
}

[PlayerLoader]
internal sealed class SecondStatsLoader : IPlayerLoader<FixtureStats>
{
    public ValueTask<FixtureStats?> LoadAsync(int playerId, CancellationToken cancellationToken) => ValueTask.FromResult<FixtureStats?>(null);
}

[PlayerLoader]
internal sealed class OrphanLoader : IPlayerLoader<OrphanComponent>
{
    public ValueTask<OrphanComponent?> LoadAsync(int playerId, CancellationToken cancellationToken) => ValueTask.FromResult<OrphanComponent?>(null);
}

[PlayerSaver]
internal sealed class OrphanSaver : IPlayerSaver<OrphanComponent>
{
    public Action? Stage(int playerId, OrphanComponent component) => null;
}

internal static class StorageFixtures
{
    public static readonly Type[] Valid =
    [
        typeof(FixtureStatsLoader),
        typeof(FixtureBagLoader),
        typeof(FixtureStatsSaver),
        typeof(FixtureBagSaver),
    ];
}
