using Game.Database.Configuration;

namespace Game.Database.Tests;

// Environment variables are process-wide state, so every test resets both back to unset in a
// finally block - otherwise one test's values could leak into the next (xUnit does not guarantee
// which order these run in, even though it runs this class's tests sequentially by default).
public class DatabaseSettingsTests
{
    private const string DriverVariable = "DATABASE_DRIVER";
    private const string ConnectionStringVariable = "DATABASE_CONNECTION_STRING";

    [Fact]
    public void ReturnsNullWhenNoDriverIsConfigured()
    {
        WithEnvironment(driver: null, connectionString: null, () =>
        {
            Assert.Null(DatabaseSettings.FromEnvironment());
        });
    }

    [Fact]
    public void ParsesSqlServer()
    {
        WithEnvironment("sqlsrv", "Server=localhost;Database=Test;", () =>
        {
            var settings = DatabaseSettings.FromEnvironment();

            Assert.NotNull(settings);
            Assert.Equal(DatabaseDriver.SqlServer, settings.Driver);
            Assert.Equal("Server=localhost;Database=Test;", settings.ConnectionString);
        });
    }

    [Fact]
    public void ParsesMySqlCaseInsensitivelyWithSurroundingWhitespace()
    {
        WithEnvironment("  MySQL  ", "Server=localhost;Database=Test;", () =>
        {
            var settings = DatabaseSettings.FromEnvironment();

            Assert.NotNull(settings);
            Assert.Equal(DatabaseDriver.MySql, settings.Driver);
        });
    }

    [Fact]
    public void ThrowsForAnUnsupportedDriverValue()
    {
        WithEnvironment("postgres", "Server=localhost;Database=Test;", () =>
        {
            var ex = Assert.Throws<InvalidOperationException>(() => DatabaseSettings.FromEnvironment());
            Assert.Contains(DriverVariable, ex.Message);
        });
    }

    [Fact]
    public void ThrowsWhenConnectionStringIsMissingButDriverIsSet()
    {
        WithEnvironment("sqlsrv", connectionString: null, () =>
        {
            var ex = Assert.Throws<InvalidOperationException>(() => DatabaseSettings.FromEnvironment());
            Assert.Contains(ConnectionStringVariable, ex.Message);
        });
    }

    private static void WithEnvironment(string? driver, string? connectionString, Action assertion)
    {
        Environment.SetEnvironmentVariable(DriverVariable, driver);
        Environment.SetEnvironmentVariable(ConnectionStringVariable, connectionString);

        try
        {
            assertion();
        }
        finally
        {
            Environment.SetEnvironmentVariable(DriverVariable, null);
            Environment.SetEnvironmentVariable(ConnectionStringVariable, null);
        }
    }
}
