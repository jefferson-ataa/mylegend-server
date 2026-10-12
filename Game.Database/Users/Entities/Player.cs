namespace Game.Database.Users.Entities;

public sealed class Player
{
    public int Id { get; set; }

    public int AccountId { get; set; }

    public Account Account { get; set; } = null!;

    public string NickName { get; set; } = "";

    public int Sex { get; set; }

    public int Pic { get; set; }

    public int Camp { get; set; }

    public int Job { get; set; }

    public int Grades { get; set; } = 1;

    public int Gp { get; set; }

    public int Repute { get; set; }

    public int Point { get; set; }

    public int GiftToken { get; set; }

    public int GradeProcess { get; set; }

    public int Weary { get; set; }

    public DateTime WearyRechargedAt { get; set; }

    public int WearyLimit { get; set; }

    public DateTime TaxedAt { get; set; }

    public int AlchemyCount { get; set; }

    public DateTime AlchemyAt { get; set; }

    public int LeedProcess { get; set; }

    public DateTime LeedProcessAt { get; set; }

    public long Strategy { get; set; }

    public int RefiningSoulCount { get; set; }

    public DateTime RefiningSoulAt { get; set; }

    public int NoviceProcess { get; set; }

    public byte[] QuestSite { get; set; } = [];

    public int LoginState { get; set; }

    public string FastKey { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public Castle? Castle { get; set; }

    public LoginSession? LoginSession { get; set; }

    public List<BuildOrder> BuildOrders { get; set; } = [];

    public List<Quest> Quests { get; set; } = [];

    public List<Leed> Leeds { get; set; } = [];

    public List<CampaignRank> CampaignRanks { get; set; } = [];

    public List<Pawn> Pawns { get; set; } = [];

    public List<Land> Lands { get; set; } = [];

    public List<Item> Items { get; set; } = [];
}
