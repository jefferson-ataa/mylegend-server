using Game.Database.Templates;
using Game.Database.Templates.Entities;

namespace Game.Database.Tests;

public class TemplateCatalogTests
{
    [Fact]
    public void KeepsTheRowsInSectionOrder()
    {
        var catalog = Loaded(
            Building(3, 90103),
            Building(1, 40201),
            Building(2, 120101));

        Assert.Equal([90103, 40201, 120101], catalog.All<BuildingTempInfo>().Select(building => building.TemplateId));
    }

    [Fact]
    public void FindsByTheNaturalKey()
    {
        var catalog = Loaded(Building(1, 40201), Building(2, 90103));

        Assert.Equal(90103, catalog.Get<BuildingTempInfo>(90103).TemplateId);
        Assert.Null(catalog.Find<BuildingTempInfo>(12345));
    }

    [Fact]
    public void GetThrowsForAMissingKey()
    {
        var catalog = Loaded(Building(1, 40201));

        var exception = Assert.Throws<KeyNotFoundException>(() => catalog.Get<BuildingTempInfo>(12345));

        Assert.Contains("12345", exception.Message);
    }

    [Fact]
    public void TablesWithoutANaturalKeyCannotBeSearchedByKey()
    {
        var catalog = Loaded();

        Assert.Empty(catalog.All<DropViewInfo>());
        Assert.Throws<InvalidOperationException>(() => catalog.Find<DropViewInfo>(1));
    }

    [Fact]
    public void RejectsADuplicateNaturalKey()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Loaded(Building(1, 40201), Building(2, 40201)));

        Assert.Contains("BuildingTempInfo", exception.Message);
        Assert.Contains("40201", exception.Message);
    }

    [Fact]
    public void ThrowsUntilLoaded()
    {
        var catalog = new TemplateCatalog();

        Assert.False(catalog.IsLoaded);
        Assert.Throws<InvalidOperationException>(() => catalog.All<BuildingTempInfo>());
    }

    [Fact]
    public void CountsEveryRow()
    {
        Assert.Equal(2, Loaded(Building(1, 40201), Building(2, 90103)).RowCount);
    }

    private static BuildingTempInfo Building(int rowNumber, int templateId) =>
        new() { RowNumber = rowNumber, TemplateId = templateId, SonType = templateId / 100 };

    private static TemplateCatalog Loaded(params BuildingTempInfo[] buildings)
    {
        using var context = TemplateModel.CreateContext();

        var rows = TemplateTables.All.ToDictionary(
            table => table.EntityType,
            table => table.EntityType == typeof(BuildingTempInfo) ? buildings.Cast<object>().ToList() : (IReadOnlyList<object>)[]);

        var catalog = new TemplateCatalog();
        catalog.Load(context.Model, rows);

        return catalog;
    }
}
