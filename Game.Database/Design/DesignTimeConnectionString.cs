namespace Game.Database.Design;

// `dotnet ef migrations add` never actually opens a connection - it only needs a syntactically
// plausible string to hand the provider. Reads DATABASE_CONNECTION_STRING from the environment
// when set (so `dotnet ef database update` against a real box still works), otherwise falls back
// to an obvious placeholder rather than failing the whole `migrations add` command over something
// that command never uses.
internal static class DesignTimeConnectionString
{
    private const string Placeholder = "Server=design-time-placeholder;Database=design-time-placeholder;";

    public static string Resolve() =>
        Environment.GetEnvironmentVariable("DATABASE_CONNECTION_STRING") is { Length: > 0 } value
            ? value
            : Placeholder;
}
