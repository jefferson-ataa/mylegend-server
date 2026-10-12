using Game.Server.Quests;

namespace Game.Server.GameObjects;

public sealed class PlayerQuests(IEnumerable<PlayerQuests.Quest> quests) : PlayerComponent
{
    private readonly List<Quest> _quests = quests.ToList();
    private readonly HashSet<int> _stored = quests.Select(quest => quest.QuestId).ToHashSet();
    private readonly HashSet<int> _removed = [];
    private readonly Dictionary<int, BaseQuest> _tracked = [];
    private readonly List<Quest> _changed = [];

    public IReadOnlyList<Quest> All => _quests;

    public Quest? Find(int questId) => _quests.Find(quest => quest.QuestId == questId);

    public Quest? FindAccepted(int questId) => Find(questId) is { Accepted: true } quest ? quest : null;

    public Quest CompleteRepeatable(int questId, DateTime utcNow, bool sameGameDay)
    {
        var position = _quests.FindIndex(quest => quest.QuestId == questId && quest.Accepted);

        if (position < 0)
        {
            throw new InvalidOperationException($"Quest {questId} was not accepted");
        }

        var quest = _quests[position];
        _quests[position] = quest with
        {
            Condition1 = 0,
            Condition2 = 0,
            Condition3 = 0,
            Condition4 = 0,
            RepeatFinish = sameGameDay ? quest.RepeatFinish + 1 : 1,
            Accepted = false,
            CompletedAt = utcNow,
        };
        Changed();

        return _quests[position];
    }

    public Quest AcceptAgain(int questId, DateTime utcNow, bool sameGameDay)
    {
        var position = _quests.FindIndex(quest => quest.QuestId == questId && !quest.Accepted);

        if (position < 0)
        {
            throw new InvalidOperationException($"Quest {questId} is not waiting to be repeated");
        }

        var quest = _quests[position];
        _quests[position] = quest with { Accepted = true, AddedAt = utcNow, RepeatFinish = sameGameDay ? quest.RepeatFinish : 0 };
        Changed();

        return _quests[position];
    }

    public static bool SameGameDay(DateTime localA, DateTime localB, int resetHour) =>
        localA.AddHours(-resetHour).Date == localB.AddHours(-resetHour).Date;

    public bool IsStored(int questId) => _stored.Contains(questId);

    public IReadOnlyCollection<int> Removed => _removed;

    public void Add(Quest quest)
    {
        if (Find(quest.QuestId) is not null)
        {
            throw new InvalidOperationException($"Quest {quest.QuestId} was already accepted");
        }

        _quests.Add(quest);
        _removed.Remove(quest.QuestId);
        Changed();
    }

    public void Remove(int questId)
    {
        if (_quests.RemoveAll(quest => quest.QuestId == questId) == 0)
        {
            throw new InvalidOperationException($"Quest {questId} was not accepted");
        }

        if (_stored.Contains(questId))
        {
            _removed.Add(questId);
        }

        Changed();
    }

    public BaseQuest? Tracked(int questId) => _tracked.GetValueOrDefault(questId);

    public void Track(BaseQuest quest) => _tracked[quest.QuestId] = quest;

    public BaseQuest? Untrack(int questId) => _tracked.Remove(questId, out var quest) ? quest : null;

    public void MarkChanged(Quest quest)
    {
        _changed.RemoveAll(changed => changed.QuestId == quest.QuestId);
        _changed.Add(quest);
    }

    public IReadOnlyList<Quest> TakeChanged()
    {
        var changed = _changed.ToList();
        _changed.Clear();

        return changed;
    }

    public Quest AddToCondition(int questId, int index, int amount)
    {
        var position = _quests.FindIndex(quest => quest.QuestId == questId);

        if (position < 0)
        {
            throw new InvalidOperationException($"Quest {questId} was not accepted");
        }

        var quest = _quests[position];
        quest = index switch
        {
            0 => quest with { Condition1 = quest.Condition1 + amount },
            1 => quest with { Condition2 = quest.Condition2 + amount },
            2 => quest with { Condition3 = quest.Condition3 + amount },
            3 => quest with { Condition4 = quest.Condition4 + amount },
            _ => throw new ArgumentOutOfRangeException(nameof(index), index, "Quests have four conditions"),
        };

        _quests[position] = quest;
        Changed();

        return quest;
    }

    public void MarkStored(IEnumerable<int> inserted, IEnumerable<int> deleted)
    {
        _stored.UnionWith(inserted);
        _stored.ExceptWith(deleted);
        _removed.ExceptWith(deleted);
    }

    public sealed record Quest(
        int QuestId,
        int Condition1,
        int Condition2,
        int Condition3,
        int Condition4,
        int RepeatFinish,
        DateTime AddedAt,
        bool Accepted = true,
        DateTime? CompletedAt = null);
}
