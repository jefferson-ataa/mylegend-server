namespace Game.Database.Design;

internal static class DesignTimeConnectionString
{
    private const string Placeholder = "Server=design-time-placeholder;Database=design-time-placeholder;";

    public static string Resolve(string variable) =>
        Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value
            ? value
            : Placeholder;
}
