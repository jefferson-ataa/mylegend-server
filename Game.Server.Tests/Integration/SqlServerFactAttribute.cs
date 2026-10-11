namespace Game.Server.Tests.Integration;

internal sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestUserDatabase.ConnectionStringVariable)))
        {
            Skip = $"{TestUserDatabase.ConnectionStringVariable} is not set";
        }
    }
}
