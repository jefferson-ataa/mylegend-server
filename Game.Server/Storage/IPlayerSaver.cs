using Game.Server.GameObjects;

namespace Game.Server.Storage;

public interface IPlayerSaver<in TComponent>
    where TComponent : PlayerComponent
{
    Action? Stage(int playerId, TComponent component);
}
