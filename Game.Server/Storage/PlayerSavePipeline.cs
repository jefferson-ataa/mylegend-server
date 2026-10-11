using System.Reflection;
using Game.Database.Users;
using Game.Server.GameObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Game.Server.Storage;

public sealed class PlayerSavePipeline
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PlayerSavePipeline> _logger;
    private readonly IReadOnlyList<Step> _steps;

    public PlayerSavePipeline(IServiceScopeFactory scopeFactory, PlayerLoadPipeline loads, ILogger<PlayerSavePipeline> logger)
        : this(scopeFactory, loads, logger, typeof(PlayerSavePipeline).Assembly.GetTypes())
    {
    }

    internal PlayerSavePipeline(IServiceScopeFactory scopeFactory, PlayerLoadPipeline loads, ILogger<PlayerSavePipeline> logger, IEnumerable<Type> candidateTypes)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _steps = StorageDiscovery.Discover<PlayerSaverAttribute>(candidateTypes, typeof(IPlayerSaver<>), attribute => attribute.Order)
            .Select(found => new Step(
                found.Component,
                (Func<IServiceProvider, int, PlayerComponent, Action?>)typeof(PlayerSavePipeline)
                    .GetMethod(nameof(CreateInvoker), BindingFlags.NonPublic | BindingFlags.Static)!
                    .MakeGenericMethod(found.Component)
                    .Invoke(null, [found.Implementation])!))
            .ToArray();

        var saved = _steps.Select(step => step.Component).ToHashSet();
        var loaded = loads.Components.ToHashSet();

        if (loaded.Except(saved).FirstOrDefault() is { } withoutSaver)
        {
            throw new InvalidOperationException($"{withoutSaver.Name} has a [PlayerLoader] but no [PlayerSaver]");
        }

        if (saved.Except(loaded).FirstOrDefault() is { } withoutLoader)
        {
            throw new InvalidOperationException($"{withoutLoader.Name} has a [PlayerSaver] but no [PlayerLoader]");
        }
    }

    public async Task<bool> SaveAsync(GamePlayer player, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();

            var staged = new List<(PlayerComponent Component, long Version, Action? AfterSave)>();

            await player.Lock.WaitAsync(cancellationToken);

            try
            {
                foreach (var step in _steps)
                {
                    if (player.Find(step.Component) is not { IsDirty: true } component)
                    {
                        continue;
                    }

                    var version = component.Version;

                    staged.Add((component, version, step.Stage(scope.ServiceProvider, player.PlayerId, component)));
                }
            }
            finally
            {
                player.Lock.Release();
            }

            if (staged.Count == 0)
            {
                return true;
            }

            if (scope.ServiceProvider.GetService<UserDbContext>() is { } database && database.ChangeTracker.HasChanges())
            {
                await database.SaveChangesAsync(cancellationToken);
            }

            foreach (var (component, version, afterSave) in staged)
            {
                afterSave?.Invoke();
                component.MarkSaved(version);
            }

            _logger.LogDebug(
                "Saved {Components} for player {PlayerId}",
                string.Join(", ", staged.Select(item => item.Component.GetType().Name)),
                player.PlayerId);

            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Failed to save player {PlayerId}; its changes stay in memory", player.PlayerId);
            return false;
        }
    }

    private static Func<IServiceProvider, int, PlayerComponent, Action?> CreateInvoker<TComponent>(Type implementation)
        where TComponent : PlayerComponent
    {
        var create = ActivatorUtilities.CreateFactory(implementation, Type.EmptyTypes);

        return (services, playerId, component) =>
            ((IPlayerSaver<TComponent>)create(services, null)).Stage(playerId, (TComponent)component);
    }

    private sealed record Step(Type Component, Func<IServiceProvider, int, PlayerComponent, Action?> Stage);
}
