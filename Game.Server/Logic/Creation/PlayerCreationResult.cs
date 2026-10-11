using Game.Server.Enums;

namespace Game.Server.Logic.Creation;

public sealed record PlayerCreationResult(PlayerCreationFailure? Failure, int PlayerId = 0, int PosX = 0, int PosY = 0)
{
    public bool Succeeded => Failure is null;

    public static PlayerCreationResult Failed(PlayerCreationFailure reason) => new(reason);
}
