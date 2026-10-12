using Game.Database.Templates.Entities;
using Game.Server.GameObjects;
using Microsoft.Extensions.Logging;

namespace Game.Server.Quests;

public sealed class ClientOnlyCondition(BaseQuest quest, QuestConditionInfo info, int index, ILogger logger) : BaseCondition(quest, info, index)
{
    public override bool IsCompleted(GamePlayer player)
    {
        logger.LogWarning("Quest {QuestId} has condition type {ConditionType}, which the server cannot check yet", Quest.QuestId, Info.CondictionType);

        return false;
    }
}
