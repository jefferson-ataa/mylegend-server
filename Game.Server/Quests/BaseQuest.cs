using Game.Database.Templates.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Quests;

public sealed class BaseQuest
{
    private readonly List<BaseCondition> _conditions = [];

    public BaseQuest(QuestTempInfo template, IEnumerable<QuestConditionInfo> conditions, Func<BaseQuest, QuestConditionInfo, int, BaseCondition> create)
    {
        Template = template;
        _conditions.AddRange(conditions.Select((condition, index) => create(this, condition, index)));
    }

    public QuestTempInfo Template { get; }

    public int QuestId => Template.TemplateId;

    public IReadOnlyList<BaseCondition> Conditions => _conditions;

    public void AddToPlayer(GamePlayer player)
    {
        foreach (var condition in _conditions)
        {
            condition.AddTrigger(player);
        }
    }

    public void RemoveFromPlayer(GamePlayer player)
    {
        foreach (var condition in _conditions)
        {
            condition.RemoveTrigger(player);
        }
    }

    public bool IsCompleted(GamePlayer player) => _conditions.Count > 0 && _conditions.All(condition => condition.IsCompleted(player));

    public void Increase(GamePlayer player, int index, int amount) =>
        player.Quests.MarkChanged(player.Quests.AddToCondition(QuestId, index, amount));
}
