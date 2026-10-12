using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Quests;

public sealed class BuildingGradeCondition(BaseQuest quest, QuestConditionInfo info, int index, TemplateCatalog templates) : BaseCondition(quest, info, index)
{
    public override bool IsCompleted(GamePlayer player) =>
        player.Buildings.All
            .Select(building => templates.Get<BuildingTempInfo>(building.TemplateId))
            .Any(building => building.SonType == Para1 && building.BuildingGrade >= Info.Para2);
}
