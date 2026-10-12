namespace Game.Database.Users.Entities;

public sealed class Leed
{
    public int PlayerId { get; set; }

    public Player Player { get; set; } = null!;

    public int TemplateId { get; set; }

    public int CurrentCount { get; set; }

    public bool IsComplete { get; set; }

    public DateTime BeginDate { get; set; }
}
