namespace Game.Server.Packets.Fake;

// Separate from Game.Server.Infrastructure.ServerSettings on purpose: that class is about transport
// configuration (address, port, buffers), this is about gameplay behavior - mixing them would blur
// what each one is responsible for.
public static class FakeModeSettings
{
    private const string EnabledVariable = "FAKE_MODE";

    public static bool Enabled { get; } = ParseEnabled();

    private static bool ParseEnabled()
    {
        var value = Environment.GetEnvironmentVariable(EnabledVariable);

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (!bool.TryParse(value, out var enabled))
        {
            throw new InvalidOperationException($"Environment variable {EnabledVariable} is not a valid boolean: '{value}'");
        }

        return enabled;
    }
}
