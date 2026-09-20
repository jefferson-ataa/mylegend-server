namespace Game.Database.Configuration;

// Unlike Game.Server/Infrastructure/ServerSettings.cs, FromEnvironment() here can legitimately
// return null: no repository or entity depends on a database yet (see the plan's roadmap), so
// Game.Service must still start with zero database configuration - that is how FAKE_MODE keeps
// working today. Once DATABASE_DRIVER is set at all, though, the rest must be valid - that is a
// deliberate attempt to configure a database, and a typo there should fail fast, not silently
// skip persistence.
public sealed class DatabaseSettings
{
    private const string DriverVariable = "DATABASE_DRIVER";
    private const string ConnectionStringVariable = "DATABASE_CONNECTION_STRING";

    private DatabaseSettings(DatabaseDriver driver, string connectionString)
    {
        Driver = driver;
        ConnectionString = connectionString;
    }

    public DatabaseDriver Driver { get; }

    public string ConnectionString { get; }

    public static DatabaseSettings? FromEnvironment()
    {
        var driverValue = Environment.GetEnvironmentVariable(DriverVariable);

        if (string.IsNullOrWhiteSpace(driverValue))
        {
            return null;
        }

        return new DatabaseSettings(
            ParseDriver(driverValue),
            ParseConnectionString(Environment.GetEnvironmentVariable(ConnectionStringVariable)));
    }

    private static DatabaseDriver ParseDriver(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "sqlsrv" => DatabaseDriver.SqlServer,
            "mysql" => DatabaseDriver.MySql,
            _ => throw new InvalidOperationException(
                $"Environment variable {DriverVariable} has an unsupported value: '{value}'. Use 'sqlsrv' or 'mysql'."),
        };

    private static string ParseConnectionString(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Environment variable {ConnectionStringVariable} is required when {DriverVariable} is set.");
        }

        return value;
    }
}
