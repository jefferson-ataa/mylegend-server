using System.Text.Json;
using System.Text.Json.Serialization;
using Game.Server.Enums;

namespace Game.Server.Infrastructure;

public sealed class CampaignScripts
{
    public const string FileName = "campaign-scripts.json";
    public const string PlayerName = "{player}";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    private readonly Dictionary<(int MapId, int CampDataId), Node> _nodes;

    private CampaignScripts(Content content)
    {
        _nodes = content.Nodes.ToDictionary(node => (node.MapId, node.CampDataId));
        QuestUnlocks = content.QuestUnlocks;
        SpecialBattles = content.SpecialBattles;
    }

    public IReadOnlyList<QuestUnlock> QuestUnlocks { get; }

    public IReadOnlyDictionary<string, ScriptAction> SpecialBattles { get; }

    public static CampaignScripts Load(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var content = JsonSerializer.Deserialize<Content>(stream, JsonOptions) ?? throw new InvalidOperationException("The file is empty");

            var duplicate = content.Nodes.GroupBy(node => (node.MapId, node.CampDataId)).FirstOrDefault(group => group.Count() > 1);

            if (duplicate is not null)
            {
                throw new InvalidOperationException($"Node {duplicate.Key.CampDataId} of map {duplicate.Key.MapId} is listed more than once");
            }

            return new CampaignScripts(content);
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException or ArgumentException)
        {
            throw new InvalidOperationException($"Could not load the campaign scripts from {path}: {ex.Message}", ex);
        }
    }

    public static CampaignScripts LoadDefault() => Load(Path.Combine(AppContext.BaseDirectory, "Data", FileName));

    public Node? Find(int mapId, int campDataId) => _nodes.GetValueOrDefault((mapId, campDataId));

    public IEnumerable<Node> Of(int mapId) => _nodes.Values.Where(node => node.MapId == mapId);

    public sealed record Content(
        string Source,
        IReadOnlyList<Node> Nodes,
        IReadOnlyList<QuestUnlock> QuestUnlocks,
        IReadOnlyDictionary<string, ScriptAction> SpecialBattles);

    public sealed record Node(
        int MapId,
        int CampDataId,
        IReadOnlyList<Step> Steps,
        IReadOnlyList<ScriptAction> OnVictory,
        IReadOnlyList<PatrolPoint>? Patrol = null);

    public sealed record PatrolPoint(int X, int Y);

    public sealed record Step(CampaignTrigger On, IReadOnlyList<ScriptAction> Actions, int Script = 0);

    public sealed record ScriptAction(
        CampaignActionType Type,
        int CapturePacket = 0,
        int SceneType = 0,
        IReadOnlyList<PlotLine>? Lines = null,
        int X = 0,
        int Y = 0,
        int Delay = 0,
        int CampDataId = 0,
        int State = 0,
        int Flag = 0,
        int MapId = 0,
        int BattleType = 0,
        int PlayerLivingId = 0,
        int PlayerPos = 0,
        int PlayerCastTime = 0,
        IReadOnlyList<BattleSoldier>? Soldiers = null,
        IReadOnlyList<BattleHero>? Heroes = null,
        IReadOnlyList<BattleOrder>? Orders = null,
        int OverFrame = 0,
        IReadOnlyList<OverLiving>? OverLivings = null,
        int GpBonus = 0,
        int MapTempId = 0,
        int BattleScene = 0,
        int? PlayerSp = null,
        IReadOnlyList<int>? ArmyLivingIds = null,
        IReadOnlyList<int>? ArmyPositions = null,
        int ArmyCastTime = 0,
        IReadOnlyList<int>? ArmySkillIds = null);

    public sealed record BattleOrder(
        int Frame,
        int OrderId,
        bool IsPassive,
        int LivingId,
        int Sp,
        int SpAdded,
        int FrameNum,
        IReadOnlyList<BattleDamage> Damages,
        IReadOnlyList<BattleBuffer>? Buffers = null);

    public sealed record BattleBuffer(
        int BufferId,
        int TemplateId,
        int SourceId,
        int TargetId,
        int CurTurn,
        int ExecFrame,
        int SeeType,
        int ExeWay,
        int PressedNum,
        int MaxTurn);

    public sealed record BattleDamage(int LivingId, int DamageType, int DamageValue, int LeftValue, int ExtraData, bool Parry, int Order);

    public sealed record OverLiving(int CalcType, int LivingId, int Sp);

    public sealed record BattleSoldier(int LivingId, int TempId, int Type, int Side, int Pos, int Hp, int CastTime, IReadOnlyList<int> SkillIds);

    public sealed record BattleHero(
        int HeroId,
        int LivingId,
        int TempId,
        int Type,
        string NickName,
        int Grade,
        int Side,
        int Pos,
        int Hp,
        int Captain,
        string Res,
        int CastTime,
        IReadOnlyList<int> SkillIds);

    public sealed record PlotLine(int Index, int Direction, bool Player, int RoleId, string RoleName, string Event, string Param, string Text, int DelayTime);

    public sealed record QuestUnlock(int QuestId, int MapId, int CampDataId, int State);
}
