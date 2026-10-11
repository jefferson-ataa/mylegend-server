using Game.Database.Configuration;

namespace Game.Database.Tests;

public class DatabaseSettingsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TreatsMissingConnectionStringsAsNotConfigured(string? value)
    {
        WithEnvironment(value, value, () =>
        {
            var settings = DatabaseSettings.FromEnvironment();

            Assert.Null(settings.UserConnectionString);
            Assert.Null(settings.TemplateConnectionString);
        });
    }

    [Fact]
    public void ReadsBothConnectionStringsWithoutSurroundingWhitespace()
    {
        WithEnvironment("  Server=a;Database=Db_Wartune_User;  ", " Server=a;Database=Db_Wartune; ", () =>
        {
            var settings = DatabaseSettings.FromEnvironment();

            Assert.Equal("Server=a;Database=Db_Wartune_User;", settings.UserConnectionString);
            Assert.Equal("Server=a;Database=Db_Wartune;", settings.TemplateConnectionString);
        });
    }

    [Fact]
    public void EachDatabaseIsConfiguredIndependently()
    {
        WithEnvironment(null, "Server=a;Database=Db_Wartune;", () =>
        {
            var settings = DatabaseSettings.FromEnvironment();

            Assert.Null(settings.UserConnectionString);
            Assert.NotNull(settings.TemplateConnectionString);
        });
    }

    private static void WithEnvironment(string? user, string? template, Action assertion)
    {
        Environment.SetEnvironmentVariable(DatabaseSettings.UserConnectionStringVariable, user);
        Environment.SetEnvironmentVariable(DatabaseSettings.TemplateConnectionStringVariable, template);

        try
        {
            assertion();
        }
        finally
        {
            Environment.SetEnvironmentVariable(DatabaseSettings.UserConnectionStringVariable, null);
            Environment.SetEnvironmentVariable(DatabaseSettings.TemplateConnectionStringVariable, null);
        }
    }
}
