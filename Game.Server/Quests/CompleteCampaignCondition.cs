using Game.Database.Templates.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Quests;

public sealed class CompleteCampaignCondition(BaseQuest quest, QuestConditionInfo info, int index) : BaseCondition(quest, info, index)
{
    public override void AddTrigger(GamePlayer player) => player.CampaignCompleted += OnCampaignCompleted;

    public override void RemoveTrigger(GamePlayer player) => player.CampaignCompleted -= OnCampaignCompleted;

    public override bool IsCompleted(GamePlayer player) => Value(player) >= Info.Para2;

    private void OnCampaignCompleted(GamePlayer player, int campaignId)
    {
        if (campaignId == Para1)
        {
            Increase(player, 1);
        }
    }
}
