using Game.Server.Enums;

namespace Game.Server.GameObjects;

public sealed class GamePlayer(int playerId)
{
    private readonly Dictionary<Type, PlayerComponent> _components = [];
    private int _raising;

    public int PlayerId { get; } = playerId;

    public IPlayerSession? Session { get; private set; }

    public SemaphoreSlim Lock { get; } = new(1, 1);

    public bool LoginDataSent { get; set; }

    public bool LoginStateSent { get; set; }

    public PlayerCampaign Campaign { get; } = new();

    public PlayerBattle Battle { get; } = new();

    public PlayerOuterCityArmy OuterCityArmy { get; } = new();

    internal DateTime NextSaveAt { get; set; }

    public IReadOnlyCollection<PlayerComponent> Components => _components.Values;

    public PlayerProfile Profile => Get<PlayerProfile>();

    public PlayerCastle Castle => Get<PlayerCastle>();

    public PlayerBuildings Buildings => Get<PlayerBuildings>();

    public PlayerBuildQueue BuildQueue => Get<PlayerBuildQueue>();

    public PlayerQuests Quests => Get<PlayerQuests>();

    public PlayerLeeds Leeds => Get<PlayerLeeds>();

    public PlayerCampaignRanks CampaignRanks => Get<PlayerCampaignRanks>();

    public PlayerPawns Pawns => Get<PlayerPawns>();

    public PlayerLands Lands => Get<PlayerLands>();

    public PlayerItems Items => Get<PlayerItems>();

    public TComponent Get<TComponent>()
        where TComponent : PlayerComponent =>
        Find(typeof(TComponent)) as TComponent
            ?? throw new InvalidOperationException($"Player {PlayerId} has no {typeof(TComponent).Name} loaded");

    public event Action<GamePlayer>? LoggedIn;

    public event Action<GamePlayer, int, int>? PawnsRecruited;

    public event Action<GamePlayer, int>? LandOccupied;

    public event Action<GamePlayer, int>? CampaignCompleted;

    public event Action<GamePlayer, int>? DiamondsSpent;

    public event Action<GamePlayer>? EventsHandled;

    public void OnLoggedIn() => Raise(() => LoggedIn?.Invoke(this));

    public void OnPawnsRecruited(int masterType, int count) => Raise(() => PawnsRecruited?.Invoke(this, masterType, count));

    public void OnLandOccupied(int sonType) => Raise(() => LandOccupied?.Invoke(this, sonType));

    public void OnCampaignCompleted(int campaignId) => Raise(() => CampaignCompleted?.Invoke(this, campaignId));

    public void OnDiamondsSpent(int amount) => Raise(() => DiamondsSpent?.Invoke(this, amount));

    public Task SendAsync<TMessage>(Opcode opcode, TMessage message) =>
        Session?.SendAsync(opcode, message, PlayerId) ?? Task.CompletedTask;

    internal PlayerComponent? Find(Type componentType) => _components.GetValueOrDefault(componentType);

    internal void Add(PlayerComponent component) => _components.Add(component.GetType(), component);

    internal void Bind(IPlayerSession session)
    {
        Session = session;
        LoginDataSent = false;
        LoginStateSent = false;
    }

    internal void Unbind() => Session = null;

    private void Raise(Action invoke)
    {
        _raising++;

        try
        {
            invoke();
        }
        finally
        {
            if (--_raising == 0)
            {
                EventsHandled?.Invoke(this);
            }
        }
    }
}
