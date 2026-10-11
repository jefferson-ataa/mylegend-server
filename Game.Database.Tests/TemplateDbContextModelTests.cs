using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Database.Templates.Newbie;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Tests;

public class TemplateDbContextModelTests
{
    [Fact]
    public void MigrationsAreUpToDateWithTheModel()
    {
        using var context = TemplateModel.CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public void MapsEveryRegisteredTemplateTableAndTheThreeNewbieTables()
    {
        using var context = TemplateModel.CreateContext();

        Assert.Equal(TemplateTables.All.Count + 3, context.Model.GetEntityTypes().Count());
        Assert.All(TemplateTables.All, table => Assert.NotNull(context.Model.FindEntityType(table.EntityType)));
        Assert.All([typeof(NewbieNode), typeof(NewbiePreload), typeof(NewbiePreloadResource)], type => Assert.NotNull(context.Model.FindEntityType(type)));
    }

    [Fact]
    public void EveryTableIsKeyedByItsPositionInTheSection()
    {
        using var context = TemplateModel.CreateContext();

        Assert.All(context.Model.GetEntityTypes(), entity =>
            Assert.Equal("RowNumber", Assert.Single(entity.FindPrimaryKey()!.Properties).Name));
    }

    [Fact]
    public void KeepsTheOriginalAttributeNamesAsColumns()
    {
        using var context = TemplateModel.CreateContext();

        var leedDrop = context.Model.FindEntityType(typeof(LeedDropInfo))!;

        Assert.Equal("itemId", leedDrop.FindProperty(nameof(LeedDropInfo.ItemId))!.GetColumnName());
    }

    [Fact]
    public void IndexesTheNaturalKeyAsUnique()
    {
        using var context = TemplateModel.CreateContext();

        var index = Assert.Single(context.Model.FindEntityType(typeof(BuildingTempInfo))!.GetIndexes());

        Assert.True(index.IsUnique);
        Assert.Equal(nameof(BuildingTempInfo.TemplateId), Assert.Single(index.Properties).Name);
    }
}
