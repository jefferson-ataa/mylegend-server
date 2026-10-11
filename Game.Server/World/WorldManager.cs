using System.Collections.Concurrent;
using com.road.yishi.proto.gateway;
using Game.Server.Infrastructure;
using Game.Server.Packets;
using Game.Server.Players;
using Game.Server.Players.Storage;
using Microsoft.Extensions.Logging;

namespace Game.Server.World;

public sealed class WorldManager(
    PlayerLoadPipeline loads,
    PlayerSavePipeline saves,
    ServerSettings settings,
    TimeProvider clock,
    ILogger<WorldManager> logger)
{
    public const string LoginOtherMessage = "Sua conta foi conectada em outro lugar.";

    public const int SaveParallelism = 4;

    public static readonly TimeSpan SaveRetryDelay = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan KickTimeout = TimeSpan.FromSeconds(2);

    private readonly ConcurrentDictionary<int, GamePlayer> _players = new();
    private readonly ConcurrentDictionary<int, SemaphoreSlim> _gates = new();

    public IReadOnlyCollection<GamePlayer> Players => _players.Values.ToArray();

    public GamePlayer? Find(int playerId) => _players.GetValueOrDefault(playerId);

    public async Task<GamePlayer?> LoginAsync(int playerId, IPlayerSession session, CancellationToken cancellationToken)
    {
        var gate = Gate(playerId);
        await gate.WaitAsync(cancellationToken);

        try
        {
            if (_players.TryGetValue(playerId, out var player))
            {
                IPlayerSession? previous;

                await player.Lock.WaitAsync(cancellationToken);

                try
                {
                    previous = player.Session;
                    player.Bind(session);
                }
                finally
                {
                    player.Lock.Release();
                }

                if (previous is not null && !ReferenceEquals(previous, session))
                {
                    await KickAsync(previous, playerId);
                }

                logger.LogInformation("Player {PlayerId} reattached to a new session, kept in memory", playerId);

                return player;
            }

            if (await loads.LoadAsync(playerId, cancellationToken) is not { } loaded)
            {
                return null;
            }

            loaded.Bind(session);
            loaded.NextSaveAt = Now + settings.SaveInterval;
            _players[playerId] = loaded;

            logger.LogInformation("Player {PlayerId} loaded, {OnlineCount} in memory", playerId, _players.Count);

            return loaded;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task LogoutAsync(GamePlayer player, IPlayerSession session, CancellationToken cancellationToken)
    {
        var gate = Gate(player.PlayerId);
        await gate.WaitAsync(cancellationToken);

        try
        {
            if (!_players.TryGetValue(player.PlayerId, out var current) || !ReferenceEquals(current, player))
            {
                return;
            }

            await player.Lock.WaitAsync(cancellationToken);

            try
            {
                if (!ReferenceEquals(player.Session, session))
                {
                    return;
                }

                player.Unbind();
            }
            finally
            {
                player.Lock.Release();
            }

            if (!await saves.SaveAsync(player, cancellationToken))
            {
                logger.LogError("Player {PlayerId} logged out but could not be saved; kept in memory", player.PlayerId);
                return;
            }

            _players.TryRemove(player.PlayerId, out _);

            logger.LogInformation("Player {PlayerId} logged out, {OnlineCount} in memory", player.PlayerId, _players.Count);
        }
        finally
        {
            gate.Release();
        }
    }

    public Task<int> SaveDueAsync(CancellationToken cancellationToken)
    {
        var now = Now;

        return SaveAsync(_players.Values.Where(player => player.NextSaveAt <= now), cancellationToken);
    }

    public Task<int> SaveAllAsync(CancellationToken cancellationToken) => SaveAsync(_players.Values, cancellationToken);

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private async Task<int> SaveAsync(IEnumerable<GamePlayer> players, CancellationToken cancellationToken)
    {
        var failed = 0;

        await Parallel.ForEachAsync(
            players.ToArray(),
            new ParallelOptions { MaxDegreeOfParallelism = SaveParallelism, CancellationToken = cancellationToken },
            async (player, token) =>
            {
                var saved = await saves.SaveAsync(player, token);

                player.NextSaveAt = Now + (saved ? settings.SaveInterval : SaveRetryDelay);

                if (!saved)
                {
                    Interlocked.Increment(ref failed);
                }
                else if (player.Session is null)
                {
                    await UnloadDetachedAsync(player, token);
                }
            });

        return failed;
    }

    private async Task UnloadDetachedAsync(GamePlayer player, CancellationToken cancellationToken)
    {
        var gate = Gate(player.PlayerId);
        await gate.WaitAsync(cancellationToken);

        try
        {
            if (player.Session is null
                && _players.TryGetValue(player.PlayerId, out var current)
                && ReferenceEquals(current, player)
                && !player.Components.Any(component => component.IsDirty))
            {
                _players.TryRemove(player.PlayerId, out _);

                logger.LogInformation("Player {PlayerId} saved after a failed logout and unloaded", player.PlayerId);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private SemaphoreSlim Gate(int playerId) => _gates.GetOrAdd(playerId, _ => new SemaphoreSlim(1, 1));

    private async Task KickAsync(IPlayerSession previous, int playerId)
    {
        try
        {
            await previous.SendAsync(Opcode.LoginOther, new GatewayMsg { NotifyMsg = LoginOtherMessage }, playerId).WaitAsync(KickTimeout);
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
            logger.LogDebug("Previous session of player {PlayerId} did not take the login-other notice", playerId);
        }

        previous.Disconnect();
    }
}
