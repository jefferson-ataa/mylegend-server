using Game.Service.ServiceControl;

namespace Game.Service.Cli;

internal static class CommandLineParser
{
    private static readonly HashSet<string> KnownOptions = new(StringComparer.OrdinalIgnoreCase)
    {
        "help", "install", "uninstall", "name", "displayName", "description", "import-templates", "import-newbie", "create-player", "nick", "new",
    };

    private static readonly HashSet<string> CreatePlayerOptions = new(StringComparer.OrdinalIgnoreCase)
    {
        "create-player", "nick", "new",
    };

    internal static CommandLineParseResult Parse(string[] args)
    {
        var options = Tokenize(args);

        var unknownOptions = options.Keys.Where(key => !KnownOptions.Contains(key)).ToArray();
        if (unknownOptions.Length > 0)
        {
            return CommandLineParseResult.FailureWithHelp(
                "Unknown option(s): {Options}",
                string.Join(", ", unknownOptions));
        }

        if (options.ContainsKey("help"))
        {
            return CommandLineParseResult.Success(new CommandLineOptions { Command = ServiceCommand.ShowHelp });
        }

        if (options.TryGetValue("import-templates", out var templateDirectory))
        {
            if (options.Count > 1)
            {
                return CommandLineParseResult.Failure("Option --import-templates cannot be combined with other options");
            }

            if (string.IsNullOrWhiteSpace(templateDirectory))
            {
                return CommandLineParseResult.Failure("Option --import-templates requires a directory: --import-templates=<path>");
            }

            return CommandLineParseResult.Success(new CommandLineOptions
            {
                Command = ServiceCommand.ImportTemplates,
                TemplateDirectory = templateDirectory,
            });
        }

        if (options.TryGetValue("import-newbie", out var newbieFile))
        {
            if (options.Count > 1)
            {
                return CommandLineParseResult.Failure("Option --import-newbie cannot be combined with other options");
            }

            if (string.IsNullOrWhiteSpace(newbieFile))
            {
                return CommandLineParseResult.Failure("Option --import-newbie requires a file: --import-newbie=<path to newbie.xml>");
            }

            return CommandLineParseResult.Success(new CommandLineOptions
            {
                Command = ServiceCommand.ImportNewbie,
                NewbieFile = newbieFile,
            });
        }

        if (options.TryGetValue("create-player", out var userName))
        {
            if (options.Keys.Any(key => !CreatePlayerOptions.Contains(key)))
            {
                return CommandLineParseResult.Failure("Option --create-player can only be combined with --nick and --new");
            }

            if (string.IsNullOrWhiteSpace(userName))
            {
                return CommandLineParseResult.Failure("Option --create-player requires a user name: --create-player=<user>");
            }

            if (options.TryGetValue("nick", out var nickName) && string.IsNullOrWhiteSpace(nickName))
            {
                return CommandLineParseResult.Failure("Option --nick requires a non-empty value");
            }

            if (options.TryGetValue("new", out var newValue) && newValue is not null)
            {
                return CommandLineParseResult.Failure("Option --new takes no value");
            }

            return CommandLineParseResult.Success(new CommandLineOptions
            {
                Command = ServiceCommand.CreatePlayer,
                UserName = userName,
                NickName = nickName ?? userName,
                NewAccount = options.ContainsKey("new"),
            });
        }

        var install = options.ContainsKey("install");
        var uninstall = options.ContainsKey("uninstall");

        if (install && uninstall)
        {
            return CommandLineParseResult.Failure("Options --install and --uninstall cannot be used together");
        }

        if (!install && !uninstall)
        {
            return CommandLineParseResult.Success(new CommandLineOptions { Command = ServiceCommand.RunServer });
        }

        if (options.TryGetValue("name", out var nameValue) && string.IsNullOrWhiteSpace(nameValue))
        {
            return CommandLineParseResult.Failure("Option --name requires a non-empty value");
        }

        var serviceName = nameValue ?? ServiceDefaults.ServiceName;

        if (uninstall)
        {
            return CommandLineParseResult.Success(new CommandLineOptions
            {
                Command = ServiceCommand.Uninstall,
                ServiceName = serviceName,
            });
        }

        if (options.TryGetValue("displayName", out var displayNameValue) && string.IsNullOrWhiteSpace(displayNameValue))
        {
            return CommandLineParseResult.Failure("Option --displayName requires a non-empty value");
        }

        if (options.TryGetValue("description", out var descriptionValue) && string.IsNullOrWhiteSpace(descriptionValue))
        {
            return CommandLineParseResult.Failure("Option --description requires a non-empty value");
        }

        return CommandLineParseResult.Success(new CommandLineOptions
        {
            Command = ServiceCommand.Install,
            ServiceName = serviceName,
            DisplayName = displayNameValue ?? ServiceDefaults.DisplayName,
            Description = descriptionValue,
        });
    }

    private static Dictionary<string, string?> Tokenize(string[] args)
    {
        var parsed = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var argument in args)
        {
            if (!argument.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            var token = argument[2..];
            var separatorIndex = token.IndexOf('=');

            if (separatorIndex < 0)
            {
                parsed[token] = null;
            }
            else
            {
                parsed[token[..separatorIndex]] = token[(separatorIndex + 1)..];
            }
        }

        return parsed;
    }
}
