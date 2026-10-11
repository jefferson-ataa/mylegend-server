namespace Game.Database.Users.Entities;

public sealed class BuildOrder
{
    public int Id { get; set; }

    public int PlayerId { get; set; }

    public Player Player { get; set; } = null!;

    public int OrderId { get; set; }

    public int OrderType { get; set; }

    public DateTime BeginTime { get; set; }

    public int NeedTime { get; set; }
}
