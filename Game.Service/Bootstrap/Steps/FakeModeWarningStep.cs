using Game.Server.Packets.Fake;
using Serilog;

namespace Game.Service.Bootstrap.Steps;

// Runs after SerilogLoggingStep so Log.Logger is already configured. Exists purely so FAKE_MODE=true
// can never slip into a real deployment unnoticed - it shows up in the log on every single startup.
[BootstrapStep(Order = 300, Name = "Fake mode warning")]
internal sealed class FakeModeWarningStep : BootstrapStepBase
{
    internal override ValueTask ExecuteAsync(CancellationToken cancellationToken)
    {
        if (FakeModeSettings.Enabled)
        {
            Log.Warning("FAKE MODE ENABLED - clients will receive fabricated data instead of real game state");
        }

        return ValueTask.CompletedTask;
    }
}
