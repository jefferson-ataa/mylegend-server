namespace Game.Server.Players.Creation;

public sealed record PlayerCreationResult(PlayerCreationResult.FailureReason? Failure, int PlayerId = 0, int PosX = 0, int PosY = 0)
{
    public enum FailureReason
    {
        InvalidUserName,
        InvalidNickName,
        NickNameTaken,
        NoFreeCastlePosition,
    }

    public bool Succeeded => Failure is null;

    public static PlayerCreationResult Failed(FailureReason reason) => new(reason);
}
