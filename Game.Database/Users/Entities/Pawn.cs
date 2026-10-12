namespace Game.Database.Users.Entities;

public sealed class Pawn
{
    public int PlayerId { get; set; }

    public Player Player { get; set; } = null!;

    public int SonType { get; set; }

    public int TemplateId { get; set; }

    public int OwnPawns { get; set; }

    public int InArmy { get; set; }
}
