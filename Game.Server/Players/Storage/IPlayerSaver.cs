namespace Game.Server.Players.Storage;

public interface IPlayerSaver<in TComponent>
    where TComponent : PlayerComponent
{
    Action? Stage(int playerId, TComponent component);
}
