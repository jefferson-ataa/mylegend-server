using Game.Database.Templates.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Quests;

public sealed class OccupyLandCondition(BaseQuest quest, QuestConditionInfo info, int index) : BaseCondition(quest, info, index)
{
    public override void AddTrigger(GamePlayer player) => player.LandOccupied += OnLandOccupied;

    public override void RemoveTrigger(GamePlayer player) => player.LandOccupied -= OnLandOccupied;

    public override bool IsCompleted(GamePlayer player) => Value(player) >= Info.Para2;

    private void OnLandOccupied(GamePlayer player, int sonType)
    {
        if (sonType == Para1)
        {
            Increase(player, 1);
        }
    }
}
