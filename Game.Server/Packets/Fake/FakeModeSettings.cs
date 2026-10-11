namespace Game.Server.Packets.Fake;

public sealed class FakeModeSettings(bool enabled)
{
    private const string EnabledVariable = "FAKE_MODE";

    public bool Enabled { get; } = enabled;

    public static FakeModeSettings FromEnvironment()
    {
        var value = Environment.GetEnvironmentVariable(EnabledVariable);

        if (string.IsNullOrWhiteSpace(value))
        {
            return new FakeModeSettings(false);
        }

        if (!bool.TryParse(value, out var enabled))
        {
            throw new InvalidOperationException($"Environment variable {EnabledVariable} is not a valid boolean: '{value}'");
        }

        return new FakeModeSettings(enabled);
    }
}
