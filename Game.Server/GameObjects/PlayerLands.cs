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

        _lands.Add(new Land(landId, occupiedAt));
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

    public void MarkStored(IEnumerable<int> inserted, IEnumerable<int> deleted)
    {
        _stored.UnionWith(inserted);
        _stored.ExceptWith(deleted);
        _removed.ExceptWith(deleted);
    }

    public sealed record Land(int LandId, DateTime OccupiedAt);
}
