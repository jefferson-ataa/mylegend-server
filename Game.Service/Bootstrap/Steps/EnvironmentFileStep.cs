using DotNetEnv;

namespace Game.Service.Bootstrap.Steps;

[BootstrapStep(Order = 100, Name = "Environment file")]
internal sealed class EnvironmentFileStep : BootstrapStepBase
{
    internal override ValueTask ExecuteAsync(CancellationToken cancellationToken)
    {
        var envFilePath = Path.Combine(Directory.GetCurrentDirectory(), ".env");

        if (File.Exists(envFilePath))
        {
            Env.Load(envFilePath);
        }

        return ValueTask.CompletedTask;
    }
}
