namespace Game.Database.Users.Entities;

public sealed class CampaignRank
{
    public int PlayerId { get; set; }

    public Player Player { get; set; } = null!;

    public int CampaignId { get; set; }

    public int Rank { get; set; }
}
