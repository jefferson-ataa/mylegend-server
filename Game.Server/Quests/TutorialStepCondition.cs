using Game.Database.Templates.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Quests;

public sealed class TutorialStepCondition(BaseQuest quest, QuestConditionInfo info, int index) : BaseCondition(quest, info, index)
{
    public override bool IsCompleted(GamePlayer player) => player.Profile.NoviceProcess > Para1;
}
