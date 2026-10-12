namespace Game.Server.GameObjects;

public sealed class PlayerLands(IEnumerable<PlayerLands.Land> lands) : PlayerComponent
{
    private readonly List<Land> _lands = lands.ToList();
    private readonly HashSet<int> _stored = lands.Select(land => land.LandId).ToHashSet();

    public IReadOnlyList<Land> All => _lands;

    public bool Has(int landId) => _lands.Exists(land => land.LandId == landId);

    public bool IsStored(int landId) => _stored.Contains(landId);

    public void Occupy(int landId, DateTime occupiedAt)
    {
        if (Has(landId))
        {
            return;
        }

        _lands.Add(new Land(landId, occupiedAt));
        Changed();
    }

    public void MarkStored(IEnumerable<int> inserted) => _stored.UnionWith(inserted);

    public sealed record Land(int LandId, DateTime OccupiedAt);
}
