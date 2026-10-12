namespace Game.Database.Users.Entities;

public sealed class Land
{
    public int PlayerId { get; set; }

    public Player Player { get; set; } = null!;

    public int LandId { get; set; }

    public DateTime OccupiedAt { get; set; }

    public DateTime YieldedAt { get; set; }
}
