using Game.Server.Infrastructure;

namespace Game.Server.GameObjects;

public sealed class PlayerBattle
{
    public Fight? Current { get; private set; }

    public int HeroSp { get; set; }

    public Fight Start(int mapId, CampaignScripts.Node node, CampaignScripts.ScriptAction setup)
    {
        Current = new Fight(Guid.NewGuid().ToString(), mapId, node.CampDataId, setup, node.OnVictory);

        return Current;
    }

    public void End() => Current = null;

    public sealed record Fight(
        string BattleId,
        int MapId,
        int CampDataId,
        CampaignScripts.ScriptAction Setup,
        IReadOnlyList<CampaignScripts.ScriptAction> OnVictory)
    {
        public bool Loaded { get; set; }
    }
}
