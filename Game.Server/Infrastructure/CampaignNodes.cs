using System.Text.Json;
using System.Text.Json.Serialization;

namespace Game.Server.Infrastructure;

public sealed class CampaignNodes
{
    public const string FileName = "campaign-nodes.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private readonly Dictionary<int, IReadOnlyList<Node>> _nodesByMap;

    private CampaignNodes(Dictionary<int, IReadOnlyList<Node>> nodesByMap)
    {
        _nodesByMap = nodesByMap;
    }

    public static CampaignNodes Load(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var content = JsonSerializer.Deserialize<Content>(stream, JsonOptions) ?? throw new InvalidOperationException("The file is empty");

            var duplicate = content.Maps.GroupBy(map => map.MapId).FirstOrDefault(group => group.Count() > 1);

            if (duplicate is not null)
            {
                throw new InvalidOperationException($"Map {duplicate.Key} is listed more than once");
            }

            return new CampaignNodes(content.Maps.ToDictionary(map => map.MapId, map => map.Nodes));
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException)
        {
            throw new InvalidOperationException($"Could not load the campaign nodes from {path}: {ex.Message}", ex);
        }
    }

    public static CampaignNodes LoadDefault() => Load(Path.Combine(AppContext.BaseDirectory, "Data", FileName));

    public IReadOnlyList<Node> Of(int mapId) => _nodesByMap.TryGetValue(mapId, out var nodes) ? nodes : [];

    public sealed record Content(string Source, IReadOnlyList<MapNodes> Maps);

    public sealed record MapNodes(int MapId, int CapturePacket, IReadOnlyList<Node> Nodes);

    public sealed record Node(
        int NodeId,
        int CampDataId,
        string NodeName,
        int MasterType,
        int SonType,
        string PreNodeIds,
        string NextNodeIds,
        int State,
        int RefreshSpeed,
        int PosX,
        int PosY,
        int CurX,
        int CurY,
        int Level,
        int StyleType,
        int AttackTypes,
        int NameColor,
        int SizeType,
        int Toward,
        int Resource,
        int ResetX,
        int ResetY,
        int FixX,
        int FixY,
        int HeroTemplateId,
        int HandlerRange,
        int FightCapacity,
        int Param1,
        int Param2,
        string Param3,
        string Param4,
        string Param5);
}
