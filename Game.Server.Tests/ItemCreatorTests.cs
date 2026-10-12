using Game.Database.Templates.Entities;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class ItemCreatorTests
{
    private static readonly int[] Pool =
    [
        70402, 70403, 70404, 70502, 70503, 70504, 70602, 70603, 70604, 70902, 70903, 70904,
    ];

    [Fact]
    public void EquipmentWithADefaultSkillKeepsIt()
    {
        var bow = TestTemplates.Items.Single(item => item.TemplateId == 1012002);

        Assert.Equal(70202, TestServices.OfflineItemCreator().RandomSkill(bow));
    }

    [Fact]
    public void EquipmentWithoutADefaultSkillDrawsFromTheWholeInferredPool()
    {
        var ring = TestTemplates.Items.Single(item => item.TemplateId == 1070002);
        var creator = TestServices.OfflineItemCreator();

        var drawn = Enumerable.Range(0, 2000).Select(_ => creator.RandomSkill(ring)).ToHashSet();

        Assert.Equal(Pool, drawn.Order());
    }

    [Fact]
    public void ItemsThatAreNotEquipmentGetNoSkill()
    {
        var pack = TestTemplates.Items.Single(item => item.TemplateId == 2060201);
        var unskilled = new ItemTempInfo { TemplateId = 1, MasterType = 1, RandomSkillCount = 0 };

        Assert.Equal((0, 0), (TestServices.OfflineItemCreator().RandomSkill(pack), TestServices.OfflineItemCreator().RandomSkill(unskilled)));
    }
}
