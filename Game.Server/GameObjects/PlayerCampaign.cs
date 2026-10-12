using Game.Server.Enums;
using Game.Server.Infrastructure;

namespace Game.Server.GameObjects;

public sealed class PlayerCampaign
{
    private readonly Dictionary<int, int> _stepsTaken = [];

    public int MapId { get; private set; }

    public int PosX { get; private set; }

    public int PosY { get; private set; }

    public bool IsOn(int mapId) => MapId != 0 && MapId == mapId;

    public void Enter(int mapId, int posX, int posY)
    {
        MapId = mapId;
        PosX = posX;
        PosY = posY;
        _stepsTaken.Clear();
    }

    public void Leave()
    {
        MapId = 0;
        _stepsTaken.Clear();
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
