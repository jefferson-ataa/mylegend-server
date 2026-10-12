using Game.Server.Enums;
using Game.Server.Infrastructure;

namespace Game.Server.GameObjects;

public sealed class PlayerCampaign
{
    private readonly Dictionary<int, int> _stepsTaken = [];
    private readonly HashSet<int> _destroyed = [];

    public int MapId { get; private set; }

    public int CampaignId { get; private set; }

    public DateTimeOffset EnteredAt { get; private set; }

    public int DamageDealt { get; private set; }

    public int DamageTaken { get; private set; }

    public bool Completed { get; private set; }

    public int PosX { get; private set; }

    public int PosY { get; private set; }

    public bool IsOn(int mapId) => MapId != 0 && MapId == mapId;

    public void Enter(int mapId, int posX, int posY, int campaignId = 0, DateTimeOffset enteredAt = default)
    {
        MapId = mapId;
        PosX = posX;
        PosY = posY;
        CampaignId = campaignId;
        EnteredAt = enteredAt;
        DamageDealt = 0;
        DamageTaken = 0;
        Completed = false;
        _stepsTaken.Clear();
        _destroyed.Clear();
    }

    public void Leave()
    {
        MapId = 0;
        CampaignId = 0;
        Completed = false;
        _stepsTaken.Clear();
        _destroyed.Clear();
    }

    public void Destroy(int campDataId, int damageDealt, int damageTaken)
    {
        _destroyed.Add(campDataId);
        DamageDealt += damageDealt;
        DamageTaken += damageTaken;
    }

    public bool Complete(IEnumerable<int> goal)
    {
        if (Completed || CampaignId == 0 || !goal.Any() || !goal.All(_destroyed.Contains))
        {
            return false;
        }

        Completed = true;

        return true;
    }

    public void MoveTo(int posX, int posY)
    {
        PosX = posX;
        PosY = posY;
    }

    public CampaignScripts.Step? TakeStep(CampaignScripts.Node node, CampaignTrigger trigger, int script = 0)
    {
        var taken = _stepsTaken.GetValueOrDefault(node.CampDataId);

        if (taken >= node.Steps.Count)
        {
            return null;
        }

        var step = node.Steps[taken];

        if (step.On != trigger || (trigger == CampaignTrigger.Callback && step.Script != script))
        {
            return null;
        }

        _stepsTaken[node.CampDataId] = taken + 1;

        return step;
    }
}
