namespace Game.Database.Users.Entities;

public sealed class Castle
{
    public int Id { get; set; }

    public int PlayerId { get; set; }

    public Player Player { get; set; } = null!;

    public string Name { get; set; } = "";

    public int MapId { get; set; }

    public int PosX { get; set; }

    public int PosY { get; set; }

    public int TemplateId { get; set; }

    public int Type { get; set; }

    public int State { get; set; }

    public int LeftEnergy { get; set; }

    public int VipType { get; set; }

    public int Gold { get; set; }

    public int Crystals { get; set; }

    public DateTime GoldAccruedAt { get; set; }

    public List<Building> Buildings { get; set; } = [];
}
