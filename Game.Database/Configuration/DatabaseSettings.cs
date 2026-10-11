namespace Game.Database.Configuration;

public sealed class DatabaseSettings
{
    public const string UserConnectionStringVariable = "USER_DATABASE_CONNECTION_STRING";
    public const string TemplateConnectionStringVariable = "TEMPLATE_DATABASE_CONNECTION_STRING";

    private DatabaseSettings(string? userConnectionString, string? templateConnectionString)
    {
        UserConnectionString = userConnectionString;
        TemplateConnectionString = templateConnectionString;
    }

    public string? UserConnectionString { get; }

    public string? TemplateConnectionString { get; }

    public static DatabaseSettings FromEnvironment() =>
        new(Read(UserConnectionStringVariable), Read(TemplateConnectionStringVariable));

    private static string? Read(string variable) =>
        Environment.GetEnvironmentVariable(variable) is { } value && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;
}
