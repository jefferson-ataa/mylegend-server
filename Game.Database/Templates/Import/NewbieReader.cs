using System.Xml.Linq;
using Game.Database.Templates.Newbie;

namespace Game.Database.Templates.Import;

public static class NewbieReader
{
    private static readonly string[] NodeAttributes =
    [
        "nodeId", "actionType", "actionParams", "conditions", "conditionParams", "conditionInverted", "conditionSymbol",
        "skipConditions", "skipConditionParams", "skipConditionInverted", "skipConditionSymbol", "backConditions",
        "backConditionParams", "backConditionInverted", "backConditionSymbol", "backId", "delayTime", "needWaitForComplete",
        "saveId", "nextId", "desc",
    ];

    public static Content Read(string xml)
    {
        var root = XDocument.Parse(xml).Root ?? throw new InvalidOperationException("newbie.xml has no root element");
        var nodes = new List<NewbieNode>();
        var preloads = new List<NewbiePreload>();
        var resources = new List<NewbiePreloadResource>();

        foreach (var element in root.Elements())
        {
            switch (element.Name.LocalName)
            {
                case "node":
                    nodes.Add(ReadNode(element, nodes.Count + 1));
                    break;
                case "preload":
                    var preload = new NewbiePreload
                    {
                        RowNumber = preloads.Count + 1,
                        FromId = int.Parse(Required(element, "fromId")),
                        ToId = int.Parse(Required(element, "toId")),
                    };
                    preloads.Add(preload);

                    foreach (var resource in element.Elements("resource"))
                    {
                        resources.Add(new NewbiePreloadResource
                        {
                            RowNumber = resources.Count + 1,
                            PreloadRowNumber = preload.RowNumber,
                            Url = Required(resource, "url"),
                        });
                    }

                    break;
                default:
                    throw new InvalidOperationException($"newbie.xml has an unknown element <{element.Name.LocalName}>");
            }
        }

        return new Content(nodes, preloads, resources);
    }

    private static NewbieNode ReadNode(XElement element, int rowNumber)
    {
        if (element.Attributes().FirstOrDefault(attribute => !NodeAttributes.Contains(attribute.Name.LocalName)) is { } unknown)
        {
            throw new InvalidOperationException($"newbie.xml node row {rowNumber} has unknown attribute '{unknown.Name.LocalName}'");
        }

        return new NewbieNode
        {
            RowNumber = rowNumber,
            NodeId = int.Parse(Required(element, "nodeId")),
            ActionType = Required(element, "actionType"),
            ActionParams = Required(element, "actionParams"),
            Conditions = Required(element, "conditions"),
            ConditionParams = Required(element, "conditionParams"),
            ConditionInverted = Required(element, "conditionInverted"),
            ConditionSymbol = Required(element, "conditionSymbol"),
            SkipConditions = Required(element, "skipConditions"),
            SkipConditionParams = Required(element, "skipConditionParams"),
            SkipConditionInverted = Required(element, "skipConditionInverted"),
            SkipConditionSymbol = Required(element, "skipConditionSymbol"),
            BackConditions = Required(element, "backConditions"),
            BackConditionParams = Required(element, "backConditionParams"),
            BackConditionInverted = Required(element, "backConditionInverted"),
            BackConditionSymbol = Required(element, "backConditionSymbol"),
            BackId = Required(element, "backId"),
            DelayTime = Required(element, "delayTime"),
            NeedWaitForComplete = Required(element, "needWaitForComplete"),
            SaveId = Required(element, "saveId"),
            NextId = Required(element, "nextId"),
            Desc = Required(element, "desc"),
            Comment = PrecedingComment(element),
        };
    }

    private static string? PrecedingComment(XElement element) =>
        element.PreviousNode is XComment comment && !comment.Value.Contains("<node", StringComparison.Ordinal)
            ? comment.Value.Trim()
            : null;

    private static string Required(XElement element, string attribute) =>
        element.Attribute(attribute)?.Value
            ?? throw new InvalidOperationException($"newbie.xml <{element.Name.LocalName}> is missing attribute '{attribute}'");

    public sealed record Content(
        IReadOnlyList<NewbieNode> Nodes,
        IReadOnlyList<NewbiePreload> Preloads,
        IReadOnlyList<NewbiePreloadResource> Resources);
}
