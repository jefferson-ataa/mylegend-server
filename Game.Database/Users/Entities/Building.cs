namespace Game.Database.Users.Entities;

public sealed class Building
{
    public int Id { get; set; }

    public int CastleId { get; set; }

    public Castle Castle { get; set; } = null!;

    public int TemplateId { get; set; }

    public int Property1 { get; set; }

    public int Property2 { get; set; }

    public DateTime CreatedAt { get; set; }
}
