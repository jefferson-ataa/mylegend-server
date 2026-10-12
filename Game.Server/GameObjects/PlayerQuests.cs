namespace Game.Server.GameObjects;

public sealed class PlayerQuests(IEnumerable<PlayerQuests.Quest> quests) : PlayerComponent
{
    private readonly List<Quest> _quests = quests.ToList();
    private readonly HashSet<int> _stored = quests.Select(quest => quest.QuestId).ToHashSet();

    public IReadOnlyList<Quest> All => _quests;

    public Quest? Find(int questId) => _quests.Find(quest => quest.QuestId == questId);

    public bool IsStored(int questId) => _stored.Contains(questId);

    public void Add(Quest quest)
    {
        if (Find(quest.QuestId) is not null)
        {
            throw new InvalidOperationException($"Quest {quest.QuestId} was already accepted");
        }

        _quests.Add(quest);
        Changed();
    }

    public void MarkStored(IEnumerable<int> questIds) => _stored.UnionWith(questIds);

    public sealed record Quest(int QuestId, int Condition1, int Condition2, int Condition3, int Condition4, int RepeatFinish, DateTime AddedAt);
}
