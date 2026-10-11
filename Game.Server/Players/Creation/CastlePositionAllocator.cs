namespace Game.Server.Players.Creation;

public static class CastlePositionAllocator
{
    public const int MaxRadius = 100;

    public static (int PosX, int PosY)? FindFree((int PosX, int PosY) origin, IReadOnlySet<(int PosX, int PosY)> occupied)
    {
        for (var radius = 0; radius <= MaxRadius; radius++)
        {
            for (var dy = -radius; dy <= radius; dy++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                    {
                        continue;
                    }

                    var candidate = (origin.PosX + dx, origin.PosY + dy);

                    if (candidate.Item1 >= 0 && candidate.Item2 >= 0 && !occupied.Contains(candidate))
                    {
                        return candidate;
                    }
                }
            }
        }

        return null;
    }
}
