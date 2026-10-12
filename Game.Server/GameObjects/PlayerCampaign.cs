using Game.Server.Enums;
using Game.Server.Infrastructure;

namespace Game.Server.GameObjects;

public sealed class PlayerCampaign
{
    private readonly Dictionary<int, int> _stepsTaken = [];
    private readonly HashSet<int> _destroyed = [];
    private readonly Dictionary<int, int> _patrolSteps = [];
    private CancellationTokenSource? _patrol;

    public int MapId { get; private set; }

    public int CampaignId { get; private set; }

    public DateTimeOffset EnteredAt { get; private set; }

    public int DamageDealt { get; private set; }

    public int DamageTaken { get; private set; }

    public bool Completed { get; private set; }

    public bool WithoutGains { get; private set; }

    public bool CardsOffered { get; private set; }

    public bool CardTaken { get; private set; }

    public int PosX { get; private set; }

    public int PosY { get; private set; }

    public bool IsOn(int mapId) => MapId != 0 && MapId == mapId;

    public void Enter(int mapId, int posX, int posY, int campaignId = 0, DateTimeOffset enteredAt = default, bool withoutGains = false)
    {
        WithoutGains = withoutGains;
        CardsOffered = false;
        CardTaken = false;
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
        _patrolSteps.Clear();
        StopPatrol();
    }

    public void Leave()
    {
        WithoutGains = false;
        CardsOffered = false;
        CardTaken = false;
        MapId = 0;
        CampaignId = 0;
        Completed = false;
        _stepsTaken.Clear();
        _destroyed.Clear();
        _patrolSteps.Clear();
        StopPatrol();
    }

    public bool IsDestroyed(int campDataId) => _destroyed.Contains(campDataId);

    public void OfferCards() => CardsOffered = true;

    public bool TakeCard()
    {
        if (!CardsOffered || CardTaken)
        {
            return false;
        }

        CardTaken = true;

        return true;
    }

    public CancellationToken StartPatrol()
    {
        StopPatrol();
        _patrol = new CancellationTokenSource();

        return _patrol.Token;
    }

    public CampaignScripts.PatrolPoint NextPatrolPoint(int campDataId, IReadOnlyList<CampaignScripts.PatrolPoint> points)
    {
        var round = Math.Max(1, 2 * (points.Count - 1));
        var step = _patrolSteps.TryGetValue(campDataId, out var last) ? (last + 1) % round : 0;
        _patrolSteps[campDataId] = step;

        return points[step < points.Count ? step : round - step];
    }

    private void StopPatrol()
    {
        _patrol?.Cancel();
        _patrol?.Dispose();
        _patrol = null;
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
