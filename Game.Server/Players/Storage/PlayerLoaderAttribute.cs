namespace Game.Server.Players.Storage;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PlayerLoaderAttribute : Attribute
{
    public int Order { get; init; }
}
