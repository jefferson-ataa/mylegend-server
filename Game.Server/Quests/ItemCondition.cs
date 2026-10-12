using Game.Database.Templates.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Quests;

public sealed class ItemCondition(BaseQuest quest, QuestConditionInfo info, int index, bool consumesItems) : BaseCondition(quest, info, index)
{
    public override bool IsCompleted(GamePlayer player) => player.Items.CountInBag(Para1) >= Info.Para2;

    public override IReadOnlyList<(PlayerItems.Item Taken, PlayerItems.Item? Left)> Finish(GamePlayer player) =>
        consumesItems ? player.Items.TakeFromBag(Para1, Info.Para2) : [];
}
