namespace Game.Server.GameObjects;

public sealed class PlayerCampaignRanks(IReadOnlyDictionary<int, int> ranks) : PlayerComponent
{
    private readonly Dictionary<int, int> _ranks = new(ranks);
    private readonly HashSet<int> _stored = ranks.Keys.ToHashSet();

    public IReadOnlyDictionary<int, int> All => _ranks;

    public bool IsStored(int campaignId) => _stored.Contains(campaignId);

    public void Record(int campaignId, int rank)
    {
        if (_ranks.TryGetValue(campaignId, out var best) && best >= rank)
        {
            return;
        }

        _ranks[campaignId] = rank;
        Changed();
    }

    public void MarkStored(IEnumerable<int> inserted) => _stored.UnionWith(inserted);
}
