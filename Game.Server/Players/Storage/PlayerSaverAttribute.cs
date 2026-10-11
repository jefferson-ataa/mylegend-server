namespace Game.Server.Players.Storage;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PlayerSaverAttribute : Attribute
{
    public int Order { get; init; }
}
