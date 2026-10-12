namespace Game.Server.GameObjects;

public sealed class PlayerLeeds(IEnumerable<PlayerLeeds.Leed> leeds) : PlayerComponent
{
    private readonly Dictionary<int, Leed> _leeds = leeds.ToDictionary(leed => leed.TemplateId);
    private readonly HashSet<int> _stored = leeds.Select(leed => leed.TemplateId).ToHashSet();
    private readonly List<Leed> _changed = [];

    public IReadOnlyCollection<Leed> All => _leeds.Values;

    public Leed? Today(int templateId, DateTime dayStart) =>
        _leeds.GetValueOrDefault(templateId) is { } leed && leed.BeginDate >= dayStart ? leed : null;

    public Leed? Count(int templateId, int passCount, DateTime localNow, DateTime dayStart)
    {
        var today = Today(templateId, dayStart);

        if (today is { IsComplete: true })
        {
            return null;
        }

        var count = (today?.CurrentCount ?? 0) + 1;
        var leed = new Leed(templateId, count, count >= passCount, today?.BeginDate ?? localNow);
        _leeds[templateId] = leed;
        Changed();

        return leed;
    }

    public void MarkChanged(Leed leed)
    {
        _changed.RemoveAll(changed => changed.TemplateId == leed.TemplateId);
        _changed.Add(leed);
    }

    public IReadOnlyList<Leed> TakeChanged()
    {
        var changed = _changed.ToList();
        _changed.Clear();

        return changed;
    }

    public bool IsStored(int templateId) => _stored.Contains(templateId);

    public void MarkStored(IEnumerable<int> inserted) => _stored.UnionWith(inserted);

    public sealed record Leed(int TemplateId, int CurrentCount, bool IsComplete, DateTime BeginDate);
}
