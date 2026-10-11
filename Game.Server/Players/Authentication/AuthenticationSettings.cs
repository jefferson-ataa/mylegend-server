namespace Game.Server.Players.Authentication;

public sealed class AuthenticationSettings(bool trustLogin)
{
    private const string TrustLoginVariable = "DEV_TRUST_LOGIN";

    public bool TrustLogin { get; } = trustLogin;

    public static AuthenticationSettings FromEnvironment()
    {
        var value = Environment.GetEnvironmentVariable(TrustLoginVariable);

        if (string.IsNullOrWhiteSpace(value))
        {
            return new AuthenticationSettings(false);
        }

        if (!bool.TryParse(value, out var trustLogin))
        {
            throw new InvalidOperationException($"Environment variable {TrustLoginVariable} is not a valid boolean: '{value}'");
        }

        return new AuthenticationSettings(trustLogin);
    }
}
