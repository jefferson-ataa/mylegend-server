using Game.Server.Packets.Fake;
using Serilog;

namespace Game.Service.Bootstrap.Steps;

[BootstrapStep(Order = 300, Name = "Development mode warning")]
internal sealed class DevelopmentModeWarningStep : BootstrapStepBase
{
    internal override ValueTask ExecuteAsync(CancellationToken cancellationToken)
    {
        if (FakeModeSettings.FromEnvironment().Enabled)
        {
            Log.Warning("FAKE MODE ENABLED - clients will receive fabricated data instead of real game state");
        }

        return ValueTask.CompletedTask;
    }
}
