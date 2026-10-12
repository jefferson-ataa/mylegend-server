using Game.Database.Templates.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Quests;

public sealed class RecruitPawnCondition(BaseQuest quest, QuestConditionInfo info, int index) : BaseCondition(quest, info, index)
{
    public override void AddTrigger(GamePlayer player) => player.PawnsRecruited += OnPawnsRecruited;

    public override void RemoveTrigger(GamePlayer player) => player.PawnsRecruited -= OnPawnsRecruited;

    public override bool IsCompleted(GamePlayer player) => Value(player) >= Info.Para2;

    private void OnPawnsRecruited(GamePlayer player, int masterType, int count)
    {
        if (masterType == Para1)
        {
            Increase(player, count);
        }
    }
}
