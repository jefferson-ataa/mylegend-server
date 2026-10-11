using System.Text.Json;
using System.Text.Json.Nodes;
using Game.Server.Infrastructure;

namespace Game.Server.Tests;

public class GameRulesTests
{
    private static readonly string ShippedFile = Path.Combine(AppContext.BaseDirectory, "Data", GameRules.FileName);

    [Fact]
    public void TheShippedFileLoadsAndEveryRuleSaysWhereItComesFrom()
    {
        var rules = GameRules.LoadDefault();

        Assert.Equal(10000, rules.Gold.BaseMax.Value);

        using var document = JsonDocument.Parse(File.ReadAllText(ShippedFile));

        foreach (var section in document.RootElement.EnumerateObject())
        {
            foreach (var rule in section.Value.EnumerateObject())
            {
                Assert.False(string.IsNullOrWhiteSpace(rule.Value.GetProperty("description").GetString()), $"{section.Name}.{rule.Name} has no description");
                Assert.False(string.IsNullOrWhiteSpace(rule.Value.GetProperty("source").GetString()), $"{section.Name}.{rule.Name} has no source");
            }
        }
    }

    [Fact]
    public void AMissingRuleStopsTheLoad()
    {
        var path = WriteVariant(root => root["gold"]!.AsObject().Remove("baseMax"));

        var error = Assert.Throws<InvalidOperationException>(() => GameRules.Load(path));

        Assert.Contains("baseMax", error.Message);
    }

    [Fact]
    public void AnUnknownStatusStopsTheLoad()
    {
        var path = WriteVariant(root => root["gold"]!["baseMax"]!["status"] = "guess");

        var error = Assert.Throws<InvalidOperationException>(() => GameRules.Load(path));

        Assert.Contains("gold.baseMax", error.Message);
    }

    private static string WriteVariant(Action<JsonNode> change)
    {
        var root = JsonNode.Parse(File.ReadAllText(ShippedFile))!;
        change(root);

        var path = Path.Combine(Path.GetTempPath(), $"game-rules-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, root.ToJsonString());

        return path;
    }
}
