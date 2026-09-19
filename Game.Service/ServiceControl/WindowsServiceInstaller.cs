using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Principal;
using System.ServiceProcess;
using Serilog;

namespace Game.Service.ServiceControl;

[SupportedOSPlatform("windows")]
internal static class WindowsServiceInstaller
{
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(30);

    internal static int Install(string serviceName, string displayName, string? description)
    {
        if (!IsElevated())
        {
            Log.Error("Administrator privileges are required to install the service");
            return 1;
        }

        using var existing = FindService(serviceName);
        if (existing is not null)
        {
            Log.Warning("Service {ServiceName} is already installed", serviceName);
            return 0;
        }

        var executablePath = Environment.ProcessPath;
        if (executablePath is null)
        {
            Log.Error("Unable to resolve the current executable path");
            return 1;
        }

        var exitCode = RunServiceControl(
            "create", serviceName,
            "binPath=", executablePath,
            "DisplayName=", displayName,
            "start=", "auto");

        if (exitCode != 0)
        {
            Log.Error("Failed to install service {ServiceName}, sc.exe exited with {ExitCode}", serviceName, exitCode);
            return 1;
        }

        if (!string.IsNullOrWhiteSpace(description))
        {
            var descriptionExitCode = RunServiceControl("description", serviceName, description);
            if (descriptionExitCode != 0)
            {
                Log.Warning(
                    "Service {ServiceName} was installed but its description could not be set, sc.exe exited with {ExitCode}",
                    serviceName,
                    descriptionExitCode);
            }
        }

        Log.Information(
            "Service {ServiceName} ({DisplayName}) installed from {ExecutablePath}",
            serviceName,
            displayName,
            executablePath);

        return 0;
    }

    internal static int Uninstall(string serviceName)
    {
        if (!IsElevated())
        {
            Log.Error("Administrator privileges are required to uninstall the service");
            return 1;
        }

        using (var service = FindService(serviceName))
        {
            if (service is null)
            {
                Log.Warning("Service {ServiceName} is not installed", serviceName);
                return 0;
            }

            if (service.Status != ServiceControllerStatus.Stopped)
            {
                Log.Information("Stopping service {ServiceName}", serviceName);
                service.Stop();
                service.WaitForStatus(ServiceControllerStatus.Stopped, StopTimeout);
            }
        }

        var exitCode = RunServiceControl("delete", serviceName);
        if (exitCode != 0)
        {
            Log.Error("Failed to uninstall service {ServiceName}, sc.exe exited with {ExitCode}", serviceName, exitCode);
            return 1;
        }

        Log.Information("Service {ServiceName} uninstalled", serviceName);
        return 0;
    }

    private static ServiceController? FindService(string serviceName)
    {
        ServiceController? match = null;

        foreach (var candidate in ServiceController.GetServices())
        {
            if (match is null && string.Equals(candidate.ServiceName, serviceName, StringComparison.OrdinalIgnoreCase))
            {
                match = candidate;
            }
            else
            {
                candidate.Dispose();
            }
        }

        return match;
    }

    private static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static int RunServiceControl(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "sc.exe",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException("Failed to start sc.exe");

        var output = process.StandardOutput.ReadToEnd().Trim();
        var error = process.StandardError.ReadToEnd().Trim();
        process.WaitForExit();

        if (output.Length > 0)
        {
            Log.Debug("sc.exe output: {Output}", output);
        }

        if (error.Length > 0)
        {
            Log.Error("sc.exe error: {Error}", error);
        }

        return process.ExitCode;
    }
}
