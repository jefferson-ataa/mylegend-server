using Game.Database.Templates.Entities;
using Game.Database.Templates.Import;

namespace Game.Database.Tests;

public class TemplateRowFactoryTests
{
    private static readonly TemplateRowFactory Factory = CreateFactory();

    [Fact]
    public void ConvertsEachAttributeToItsColumnType()
    {
        var record = new TempInfoRecord("QuestTemps", "QuestTempInfo", TemplateModel.AllColumnsOf<QuestTempInfo>(
            ("IsRepeat", "true"),
            ("StartDate", "2011-01-01 00:00:00"),
            ("TemplateId", "50")));

        var row = (QuestTempInfo)Factory.Create(record, 7);

        Assert.Equal(7, row.RowNumber);
        Assert.Equal(50, row.TemplateId);
        Assert.True(row.IsRepeat);
        Assert.Equal(new DateTime(2011, 1, 1), row.StartDate);
    }

    [Fact]
    public void MapsAttributesWhoseColumnNameDiffersFromTheProperty()
    {
        var record = new TempInfoRecord("LeedDrop", "LeedDropInfo", TemplateModel.AllColumnsOf<LeedDropInfo>(("itemId", "1234")));

        var row = (LeedDropInfo)Factory.Create(record, 1);

        Assert.Equal(1234, row.ItemId);
    }

    [Fact]
    public void RejectsAnAttributeTheTableDoesNotHave()
    {
        var record = new TempInfoRecord("DropViewInfos", "DropViewInfo", TemplateModel.AllColumnsOf<DropViewInfo>(("NewColumn", "1")));

        var exception = Assert.Throws<InvalidOperationException>(() => Factory.Create(record, 1));

        Assert.Contains("NewColumn", exception.Message);
    }

    [Fact]
    public void RejectsAMissingNonNullableColumn()
    {
        var record = new TempInfoRecord("DropViewInfos", "DropViewInfo", [new("Names", "x")]);

        Assert.Throws<InvalidOperationException>(() => Factory.Create(record, 1));
    }

    [Fact]
    public void RejectsABooleanThatIsNotLowercase()
    {
        var record = new TempInfoRecord("QuestTemps", "QuestTempInfo", TemplateModel.AllColumnsOf<QuestTempInfo>(("IsRepeat", "True")));

        Assert.Throws<InvalidOperationException>(() => Factory.Create(record, 1));
    }

    [Fact]
    public void RejectsAnUnknownSection()
    {
        Assert.Throws<InvalidOperationException>(() => Factory.Create(new TempInfoRecord("Nope", "Nope", []), 1));
    }

    private static TemplateRowFactory CreateFactory()
    {
        using var context = TemplateModel.CreateContext();

        return new TemplateRowFactory(context.Model);
    }
}
