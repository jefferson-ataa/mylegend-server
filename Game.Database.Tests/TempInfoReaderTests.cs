using Game.Database.Templates.Import;

namespace Game.Database.Tests;

public class TempInfoReaderTests
{
    [Fact]
    public void ReadsOneRecordPerElementWithAttributes()
    {
        const string text = """
            <DropViewInfos>
                <DropViewInfo CondictionType="6" Site="1" Names="Item da Loja"/>
                <DropViewInfo CondictionType="6" Site="2" Names="Poção"/>
            </DropViewInfos>
            """;

        var records = TempInfoReader.ReadSection("DropViewInfos", text).ToList();

        Assert.Equal(2, records.Count);
        Assert.All(records, record => Assert.Equal("DropViewInfo", record.Element));
        Assert.Equal(["CondictionType", "Site", "Names"], records[1].Attributes.Select(pair => pair.Key));
        Assert.Equal("Poção", records[1].Attributes[2].Value);
    }

    [Fact]
    public void KeepsLineBreaksAndLoneCarriageReturnsInsideValues()
    {
        const string text = "<X><Row A=\"line one\nline two\" B=\"icon.png\r\"/></X>";

        var record = Assert.Single(TempInfoReader.ReadSection("X", text));

        Assert.Equal("line one\nline two", record.Attributes[0].Value);
        Assert.Equal("icon.png\r", record.Attributes[1].Value);
    }

    [Fact]
    public void DecodesPredefinedAndNumericEntities()
    {
        const string text = "<X><Row A=\"&lt;b&gt; &amp; &quot;q&quot; &apos;s&apos;\" B=\"&#65;&#x42;\" C=\"&unknown; &\"/></X>";

        var record = Assert.Single(TempInfoReader.ReadSection("X", text));

        Assert.Equal("<b> & \"q\" 's'", record.Attributes[0].Value);
        Assert.Equal("AB", record.Attributes[1].Value);
        Assert.Equal("&unknown; &", record.Attributes[2].Value);
    }

    [Fact]
    public void SkipsContainersAndReadsNestedRecords()
    {
        const string text = """
            <TollgateReward>
                <ScoreRewards>
                  <ScoreReward DropId="48101" Order="1"/>
                </ScoreRewards>
                <LuckyRewards>
                  <LuckyReward TemplateId="-100" Count="1000000"/>
                </LuckyRewards>
            </TollgateReward>
            """;

        var records = TempInfoReader.ReadSection("TollgateReward", text).ToList();

        Assert.Equal(["ScoreReward", "LuckyReward"], records.Select(record => record.Element));
    }

    [Fact]
    public void EmptySelfClosingSectionHasNoRecords()
    {
        Assert.Empty(TempInfoReader.ReadSection("ChristmasItems", "<ChristmasItems/>"));
    }
}
