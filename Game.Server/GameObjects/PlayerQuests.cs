namespace Game.Server.GameObjects;

public sealed class PlayerQuests(IEnumerable<PlayerQuests.Quest> quests) : PlayerComponent
{
    private readonly List<Quest> _quests = quests.ToList();

    public IReadOnlyList<Quest> All => _quests;

    public Quest? Find(int questId) => _quests.Find(quest => quest.QuestId == questId);

    public sealed record Quest(int QuestId, int Condition1, int Condition2, int Condition3, int Condition4, int RepeatFinish, DateTime AddedAt);
}
