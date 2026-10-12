namespace Game.Database.Users.Entities;

public sealed class Quest
{
    public int PlayerId { get; set; }

    public Player Player { get; set; } = null!;

    public int QuestId { get; set; }

    public int Condition1 { get; set; }

    public int Condition2 { get; set; }

    public int Condition3 { get; set; }

    public int Condition4 { get; set; }

    public int RepeatFinish { get; set; }

    public DateTime AddedAt { get; set; }

    public bool Accepted { get; set; } = true;

    public DateTime? CompletedAt { get; set; }
}
