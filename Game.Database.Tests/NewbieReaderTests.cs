using Game.Database.Templates.Import;

namespace Game.Database.Tests;

public class NewbieReaderTests
{
    private const string Attributes =
        "actionType=\"a24\" actionParams=\"2_4\" conditions=\"c9\" conditionParams=\"11\" conditionInverted=\"\" conditionSymbol=\"\" " +
        "skipConditions=\"\" skipConditionParams=\"\" skipConditionInverted=\"\" skipConditionSymbol=\"\" backConditions=\"\" " +
        "backConditionParams=\"\" backConditionInverted=\"\" backConditionSymbol=\"\" backId=\"\" delayTime=\"\" " +
        "needWaitForComplete=\"1\" desc=\"\"";

    [Fact]
    public void ReadsTheActiveNodesWithTheTutorialNameAndSkipsTheCommentedOnes()
    {
        var xml = $"""
            <nodes>
                <!--	27000 仓库介绍	-->
                <node nodeId="27000" {Attributes} saveId="" nextId="27005" />
                <node nodeId="27005" {Attributes} saveId="28000" nextId="-1" />
                <!--
                <node nodeId="31000" {Attributes} saveId="" nextId="31005" />
                -->
            </nodes>
            """;

        var content = NewbieReader.Read(xml);

        Assert.Equal([27000, 27005], content.Nodes.Select(node => node.NodeId));
        Assert.Equal("27000 仓库介绍", content.Nodes[0].Comment);
        Assert.Null(content.Nodes[1].Comment);
        Assert.Equal(("a24", "2_4", "28000", "-1"), (content.Nodes[1].ActionType, content.Nodes[1].ActionParams, content.Nodes[1].SaveId, content.Nodes[1].NextId));
        Assert.Equal([1, 2], content.Nodes.Select(node => node.RowNumber));
    }

    [Fact]
    public void ReadsThePreloadsWithTheirResources()
    {
        const string xml = """
            <nodes>
                <preload fromId="11000" toId="11307">
                    <resource url="0,images/head/100.swf" />
                    <resource url="6,10002" />
                </preload>
                <preload fromId="24007" toId="99900">
                    <resource url="9,0" />
                </preload>
            </nodes>
            """;

        var content = NewbieReader.Read(xml);

        Assert.Equal([(1, 11000, 11307), (2, 24007, 99900)], content.Preloads.Select(preload => (preload.RowNumber, preload.FromId, preload.ToId)));
        Assert.Equal(
            [(1, "0,images/head/100.swf"), (1, "6,10002"), (2, "9,0")],
            content.Resources.Select(resource => (resource.PreloadRowNumber, resource.Url)));
    }

    [Fact]
    public void RefusesAnUnknownAttributeInsteadOfDroppingIt()
    {
        var xml = $"""<nodes><node nodeId="1" {Attributes} saveId="" nextId="-1" extra="x" /></nodes>""";

        var error = Assert.Throws<InvalidOperationException>(() => NewbieReader.Read(xml));

        Assert.Contains("extra", error.Message);
    }
}
