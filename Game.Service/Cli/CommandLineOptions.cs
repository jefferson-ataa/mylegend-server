using Game.Service.ServiceControl;

namespace Game.Service.Cli;

internal sealed record CommandLineOptions
{
    internal required ServiceCommand Command { get; init; }

    internal string ServiceName { get; init; } = ServiceDefaults.ServiceName;

    internal string DisplayName { get; init; } = ServiceDefaults.DisplayName;

    internal string? Description { get; init; }

    internal string? TemplateDirectory { get; init; }

    internal string? NewbieFile { get; init; }

    internal string? UserName { get; init; }

    internal string? NickName { get; init; }

    internal bool NewAccount { get; init; }
}
