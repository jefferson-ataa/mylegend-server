namespace Game.Server.GameObjects;

public sealed class PlayerLands(IEnumerable<PlayerLands.Land> lands) : PlayerComponent
{
    private readonly List<Land> _lands = lands.ToList();
    private readonly HashSet<int> _stored = lands.Select(land => land.LandId).ToHashSet();
    private readonly HashSet<int> _removed = [];

    public IReadOnlyList<Land> All => _lands;

    public bool Has(int landId) => _lands.Exists(land => land.LandId == landId);

    public bool IsStored(int landId) => _stored.Contains(landId);

    public IReadOnlyCollection<int> Removed => _removed;

    public void Occupy(int landId, DateTime occupiedAt)
    {
        if (Has(landId))
        {
            return;
        }

        _lands.Add(new Land(landId, occupiedAt, occupiedAt));
        _removed.Remove(landId);
        Changed();
    }

    public bool GiveUp(int landId)
    {
        if (_lands.RemoveAll(land => land.LandId == landId) == 0)
        {
            return false;
        }

        if (_stored.Contains(landId))
        {
            _removed.Add(landId);
        }

        Changed();

        return true;
    }

    public int CollectYields(DateTime utcNow, Func<int, (int RefreshSeconds, int Yield)?> yieldOf)
    {
        var gold = 0;

        for (var index = 0; index < _lands.Count; index++)
        {
            var land = _lands[index];

            if (yieldOf(land.LandId) is not { RefreshSeconds: > 0 } cycle)
            {
                continue;
            }

            var cycles = (long)Math.Floor((utcNow - land.YieldedAt).TotalSeconds / cycle.RefreshSeconds);

            if (cycles <= 0)
            {
                continue;
            }

            gold += (int)Math.Min(int.MaxValue - gold, cycles * cycle.Yield);
            _lands[index] = land with { YieldedAt = land.YieldedAt.AddSeconds(cycles * cycle.RefreshSeconds) };
        }

        if (gold > 0)
        {
            Changed();
        }

        return gold;
    }

    public void MarkStored(IEnumerable<int> inserted, IEnumerable<int> deleted)
    {
        _stored.UnionWith(inserted);
        _stored.ExceptWith(deleted);
        _removed.ExceptWith(deleted);
    }

    public sealed record Land(int LandId, DateTime OccupiedAt, DateTime YieldedAt);
}
