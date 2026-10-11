namespace Game.Server.Storage;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PlayerLoaderAttribute : Attribute
{
    public int Order { get; init; }
}
