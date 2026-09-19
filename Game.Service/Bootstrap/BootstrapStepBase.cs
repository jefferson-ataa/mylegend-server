using System.Reflection;

namespace Game.Service.Bootstrap;

internal abstract class BootstrapStepBase
{
    internal string Name
    {
        get
        {
            var attribute = GetType().GetCustomAttribute<BootstrapStepAttribute>();

            return string.IsNullOrWhiteSpace(attribute?.Name) ? GetType().Name : attribute.Name;
        }
    }

    internal abstract ValueTask ExecuteAsync(CancellationToken cancellationToken);
}
