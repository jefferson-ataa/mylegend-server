namespace Game.Server.Players.Storage;

public interface IPlayerLoader<TComponent>
    where TComponent : PlayerComponent
{
    ValueTask<TComponent?> LoadAsync(int playerId, CancellationToken cancellationToken);
}
