using System.Reflection;
using Game.Service.Cli;
using Game.Service.Hosting;
using Game.Service.ServiceControl;
using Serilog;

namespace Game.Service.Bootstrap;

internal sealed class GameServiceBootstrapper
{
    internal async Task<int> RunAsync(string[] args, CancellationToken cancellationToken = default)
    {
        foreach (var step in DiscoverSteps())
        {
            try
            {
                await step.ExecuteAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Bootstrap step '{step.Name}' failed", ex);
            }
        }

        try
        {
            return await DispatchAsync(args);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Game.Service terminated unexpectedly");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static IEnumerable<BootstrapStepBase> DiscoverSteps() =>
        typeof(GameServiceBootstrapper).Assembly
            .GetTypes()
            .Where(type => type is { IsAbstract: false, IsClass: true } && typeof(BootstrapStepBase).IsAssignableFrom(type))
            .Select(type => new { Type = type, Attribute = type.GetCustomAttribute<BootstrapStepAttribute>() })
            .Where(entry => entry.Attribute is not null)
            .OrderBy(entry => entry.Attribute!.Order)
            .Select(entry => (BootstrapStepBase)Activator.CreateInstance(entry.Type)!);

    private static async Task<int> DispatchAsync(string[] args)
    {
        var result = CommandLineParser.Parse(args);

        if (result.ErrorTemplate is not null)
        {
            Log.Error(result.ErrorTemplate, result.ErrorArguments);

            if (result.PrintHelp)
            {
                HelpText.Print();
            }

            return 1;
        }

        var options = result.Options!;

        switch (options.Command)
        {
            case ServiceCommand.ShowHelp:
                HelpText.Print();
                return 0;

            case ServiceCommand.RunServer:
                return await GameServerRunner.RunAsync();

            case ServiceCommand.ImportTemplates:
                return await TemplateImportRunner.RunAsync(options.TemplateDirectory!);

            case ServiceCommand.ImportNewbie:
                return await TemplateImportRunner.RunNewbieAsync(options.NewbieFile!);

            case ServiceCommand.CreatePlayer:
                return await PlayerCreationRunner.RunAsync(options.UserName!, options.NickName!, options.NewAccount);

            case ServiceCommand.Install:
            case ServiceCommand.Uninstall:
                if (!OperatingSystem.IsWindows())
                {
                    Log.Error("Windows service commands are only supported on Windows");
                    return 1;
                }

                return options.Command == ServiceCommand.Install
                    ? WindowsServiceInstaller.Install(options.ServiceName, options.DisplayName, options.Description)
                    : WindowsServiceInstaller.Uninstall(options.ServiceName);

            default:
                throw new InvalidOperationException($"Unhandled command {options.Command}");
        }
    }
}
