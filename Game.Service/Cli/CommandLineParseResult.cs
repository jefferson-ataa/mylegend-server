namespace Game.Service.Cli;

internal sealed record CommandLineParseResult
{
    private CommandLineParseResult()
    {
    }

    internal CommandLineOptions? Options { get; private init; }

    internal string? ErrorTemplate { get; private init; }

    internal object?[] ErrorArguments { get; private init; } = [];

    internal bool PrintHelp { get; private init; }

    internal static CommandLineParseResult Success(CommandLineOptions options) =>
        new() { Options = options };

    internal static CommandLineParseResult Failure(string errorTemplate, params object?[] errorArguments) =>
        new() { ErrorTemplate = errorTemplate, ErrorArguments = errorArguments };

    internal static CommandLineParseResult FailureWithHelp(string errorTemplate, params object?[] errorArguments) =>
        new() { ErrorTemplate = errorTemplate, ErrorArguments = errorArguments, PrintHelp = true };
}
