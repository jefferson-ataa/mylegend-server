using System.Globalization;
using Game.Database.Templates.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Quests;

public abstract class BaseCondition(BaseQuest quest, QuestConditionInfo info, int index)
{
    public QuestConditionInfo Info => info;

    public int Index => index;

    protected BaseQuest Quest => quest;

    protected int Para1 => int.TryParse(info.Para1, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;

    public int Value(GamePlayer player) =>
        player.Quests.Find(quest.QuestId) is not { } data
            ? 0
            : index switch
            {
                0 => data.Condition1,
                1 => data.Condition2,
                2 => data.Condition3,
                3 => data.Condition4,
                _ => 0,
            };

    public virtual void AddTrigger(GamePlayer player)
    {
    }

    public virtual void RemoveTrigger(GamePlayer player)
    {
    }

    public abstract bool IsCompleted(GamePlayer player);

    public virtual IReadOnlyList<(PlayerItems.Item Taken, PlayerItems.Item? Left)> Finish(GamePlayer player) => [];

    protected void Increase(GamePlayer player, int amount) => quest.Increase(player, index, amount);
}
