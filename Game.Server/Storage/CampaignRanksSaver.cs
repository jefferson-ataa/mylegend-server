using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Storage;

[PlayerSaver(Order = 47)]
public sealed class CampaignRanksSaver(UserDbContext database) : IPlayerSaver<PlayerCampaignRanks>
{
    public Action? Stage(int playerId, PlayerCampaignRanks ranks)
    {
        var inserted = new List<int>();

        foreach (var (campaignId, rank) in ranks.All)
        {
            var row = new CampaignRank { PlayerId = playerId, CampaignId = campaignId, Rank = rank };

            if (ranks.IsStored(campaignId))
            {
                database.Attach(row).Modified(nameof(CampaignRank.Rank));
            }
            else
            {
                database.CampaignRanks.Add(row);
                inserted.Add(campaignId);
            }
        }

        return inserted.Count == 0 ? null : () => ranks.MarkStored(inserted);
    }
}
