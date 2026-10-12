using Game.Server.Infrastructure;

namespace Game.Server.GameObjects;

public sealed class PlayerBattle
{
    public Fight? Current { get; private set; }

    public int HeroSp { get; set; }

    public int GpToShow { get; set; }

    public Fight Start(int mapId, int campDataId, CampaignScripts.ScriptAction setup, IReadOnlyList<CampaignScripts.ScriptAction> onVictory, int landId = 0)
    {
        Current = new Fight(Guid.NewGuid().ToString(), mapId, campDataId, setup, onVictory) { LandId = landId };

        return Current;
    }

    public void End()
    {
        Current?.StopClock();
        Current = null;
    }

    public sealed class Fight(
        string battleId,
        int mapId,
        int campDataId,
        CampaignScripts.ScriptAction setup,
        IReadOnlyList<CampaignScripts.ScriptAction> onVictory)
    {
        public const double FramesPerSecond = 25;

        private readonly HashSet<int> _usedOrders = [];
        private CancellationTokenSource? _clock;
        private DateTimeOffset? _runningSince;
        private double _framesDone;

        public string BattleId { get; } = battleId;

        public int MapId { get; } = mapId;

        public int CampDataId { get; } = campDataId;

        public bool InCampaign => CampDataId != 0;

        public int LandId { get; init; }

        public CampaignScripts.ScriptAction Setup { get; } = setup;

        public IReadOnlyList<CampaignScripts.ScriptAction> OnVictory { get; } = onVictory;

        public bool Loaded { get; set; }

        public bool Started { get; private set; }

        public bool Paused { get; set; }

        public CancellationToken StartClock(DateTimeOffset now)
        {
            Started = true;
            _runningSince = now;
            _clock = new CancellationTokenSource();

            return _clock.Token;
        }

        public void StopClock(DateTimeOffset? now = null)
        {
            if (_runningSince is { } since && now is { } stoppedAt)
            {
                _framesDone += (stoppedAt - since).TotalSeconds * FramesPerSecond;
            }

            _runningSince = null;
            _clock?.Cancel();
            _clock = null;
        }

        public double FramesLeft => Math.Max(0, Setup.OverFrame - _framesDone);

        public CampaignScripts.BattleOrder? TakeSkillOrder(int livingId, int skillId)
        {
            var orders = Setup.Orders ?? [];

            for (var index = 0; index < orders.Count; index++)
            {
                if (orders[index].LivingId == livingId && orders[index].OrderId == skillId && _usedOrders.Add(index))
                {
                    return orders[index];
                }
            }

            return null;
        }
    }
}
