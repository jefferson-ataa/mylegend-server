namespace Game.Server.Storage;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PlayerSaverAttribute : Attribute
{
    public int Order { get; init; }
}
