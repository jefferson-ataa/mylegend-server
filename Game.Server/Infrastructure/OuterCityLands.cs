using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Game.Server.Infrastructure;

public sealed class OuterCityLands
{
    public const string FileName = "outer-city-lands.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    private readonly IReadOnlyDictionary<string, CampaignScripts.ScriptAction> _battles;

    private OuterCityLands(IReadOnlyList<Land> all, IReadOnlyDictionary<string, CampaignScripts.ScriptAction> battles)
    {
        All = all;
        _battles = battles;
    }

    public IReadOnlyList<Land> All { get; }

    public CampaignScripts.ScriptAction? BattleOf(Land land) =>
        _battles.GetValueOrDefault(land.TemplateId.ToString(CultureInfo.InvariantCulture));

    public static OuterCityLands Load(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var content = JsonSerializer.Deserialize<Content>(stream, JsonOptions) ?? throw new InvalidOperationException("The file is empty");

            if (content.Lands.GroupBy(land => land.Id).FirstOrDefault(group => group.Count() > 1) is { } duplicate)
            {
                throw new InvalidOperationException($"Land {duplicate.Key} is listed more than once");
            }

            return new OuterCityLands(content.Lands, content.Battles);
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException or ArgumentException)
        {
            throw new InvalidOperationException($"Could not load the outer city lands from {path}: {ex.Message}", ex);
        }
    }

    public static OuterCityLands LoadDefault() => Load(Path.Combine(AppContext.BaseDirectory, "Data", FileName));

    public sealed record Content(string Source, IReadOnlyList<Land> Lands, IReadOnlyDictionary<string, CampaignScripts.ScriptAction> Battles);

    public sealed record Land(
        int Id,
        int MapId,
        int PosX,
        int PosY,
        int TemplateId,
        int Type,
        int Level,
        int RefreshTime,
        int FightCapacity,
        Guard Guard);

    public sealed record Guard(int Id, int ArmyId, int TemplateId, int Count);
}
