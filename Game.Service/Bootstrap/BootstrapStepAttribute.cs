namespace Game.Service.Bootstrap;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class BootstrapStepAttribute : Attribute
{
    public int Order { get; set; }

    public string Name { get; set; } = string.Empty;
}
