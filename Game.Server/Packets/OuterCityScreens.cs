namespace Game.Server.Packets;

public static class OuterCityScreens
{
    public const int TilesPerScreen = 50;

    public static HashSet<(int X, int Y)> Parse(string? screens)
    {
        var parsed = new HashSet<(int X, int Y)>();

        foreach (var screen in (screens ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = screen.Split('_');

            if (parts.Length == 2 && int.TryParse(parts[0], out var x) && int.TryParse(parts[1], out var y))
            {
                parsed.Add((x, y));
            }
        }

        return parsed;
    }

    public static (int X, int Y) Of(int tileX, int tileY) =>
        ((int)Math.Floor(tileX / (double)TilesPerScreen), (int)Math.Floor(tileY / (double)TilesPerScreen));
}
