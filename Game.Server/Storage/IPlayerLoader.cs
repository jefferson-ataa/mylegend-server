using Game.Server.GameObjects;

namespace Game.Server.Storage;

public interface IPlayerLoader<TComponent>
    where TComponent : PlayerComponent
{
    ValueTask<TComponent?> LoadAsync(int playerId, CancellationToken cancellationToken);
}
