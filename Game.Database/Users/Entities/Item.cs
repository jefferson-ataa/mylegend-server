namespace Game.Database.Users.Entities;

public sealed class Item
{
    public int Id { get; set; }

    public int PlayerId { get; set; }

    public Player Player { get; set; } = null!;

    public int TemplateId { get; set; }

    public int BagType { get; set; }

    public int ObjectId { get; set; }

    public int Pos { get; set; }

    public int Count { get; set; }

    public bool Bind { get; set; }

    public int RandomSkill1 { get; set; }

    public DateTime CreatedAt { get; set; }
}
