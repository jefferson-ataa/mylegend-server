using Serilog;

namespace Game.Service.Bootstrap.Steps;

[BootstrapStep(Order = 200, Name = "Serilog logging")]
internal sealed class SerilogLoggingStep : BootstrapStepBase
{
    internal override ValueTask ExecuteAsync(CancellationToken cancellationToken)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .CreateLogger();

        return ValueTask.CompletedTask;
    }
}
