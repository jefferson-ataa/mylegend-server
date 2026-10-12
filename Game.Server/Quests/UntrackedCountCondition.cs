using Game.Database.Templates.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Quests;

public sealed class UntrackedCountCondition(BaseQuest quest, QuestConditionInfo info, int index) : BaseCondition(quest, info, index)
{
    public override bool IsCompleted(GamePlayer player) => Value(player) >= Info.Para2;
}
