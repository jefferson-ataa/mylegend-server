using System.Reflection;
using Game.Server.GameObjects;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Game.Server.Storage;

public sealed class PlayerLoadPipeline
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PlayerLoadPipeline> _logger;
    private readonly IReadOnlyList<Step> _steps;

    public PlayerLoadPipeline(IServiceScopeFactory scopeFactory, ILogger<PlayerLoadPipeline> logger)
        : this(scopeFactory, logger, typeof(PlayerLoadPipeline).Assembly.GetTypes())
    {
    }

    internal PlayerLoadPipeline(IServiceScopeFactory scopeFactory, ILogger<PlayerLoadPipeline> logger, IEnumerable<Type> candidateTypes)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _steps = StorageDiscovery.Discover<PlayerLoaderAttribute>(candidateTypes, typeof(IPlayerLoader<>), attribute => attribute.Order)
            .Select(found => new Step(
                found.Component,
                (Func<IServiceProvider, int, CancellationToken, ValueTask<PlayerComponent?>>)typeof(PlayerLoadPipeline)
                    .GetMethod(nameof(CreateInvoker), BindingFlags.NonPublic | BindingFlags.Static)!
                    .MakeGenericMethod(found.Component)
                    .Invoke(null, [found.Implementation])!))
            .ToArray();
    }

    public IReadOnlyList<Type> Components => _steps.Select(step => step.Component).ToArray();

    public async Task<GamePlayer?> LoadAsync(int playerId, CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var player = new GamePlayer(playerId);

        foreach (var step in _steps)
        {
            if (await step.Load(scope.ServiceProvider, playerId, cancellationToken) is not { } component)
            {
                _logger.LogWarning("Player {PlayerId} cannot be loaded: no {Component} found", playerId, step.Component.Name);
                return null;
            }

            player.Add(component);
        }

        foreach (var listener in scope.ServiceProvider.GetServices<IPlayerListener>())
        {
            listener.Attach(player);
        }

        return player;
    }

    private static Func<IServiceProvider, int, CancellationToken, ValueTask<PlayerComponent?>> CreateInvoker<TComponent>(Type implementation)
        where TComponent : PlayerComponent
    {
        var create = ActivatorUtilities.CreateFactory(implementation, Type.EmptyTypes);

        return async (services, playerId, cancellationToken) =>
            await ((IPlayerLoader<TComponent>)create(services, null)).LoadAsync(playerId, cancellationToken);
    }

    private sealed record Step(Type Component, Func<IServiceProvider, int, CancellationToken, ValueTask<PlayerComponent?>> Load);
}
