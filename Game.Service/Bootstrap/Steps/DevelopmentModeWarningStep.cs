using Game.Server.Packets.Fake;
using Game.Server.Players.Authentication;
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

        if (AuthenticationSettings.FromEnvironment().TrustLogin)
        {
            Log.Warning("DEV_TRUST_LOGIN ENABLED - any existing player logs in without a valid login key");
        }

        return ValueTask.CompletedTask;
    }
}
