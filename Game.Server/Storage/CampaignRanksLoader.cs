using Game.Database.Users;
using Game.Server.GameObjects;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Storage;

[PlayerLoader(Order = 47)]
public sealed class CampaignRanksLoader(UserDbContext database) : IPlayerLoader<PlayerCampaignRanks>
{
    public async ValueTask<PlayerCampaignRanks?> LoadAsync(int playerId, CancellationToken cancellationToken) =>
        new(await database.CampaignRanks
            .AsNoTracking()
            .Where(rank => rank.PlayerId == playerId)
            .ToDictionaryAsync(rank => rank.CampaignId, rank => rank.Rank, cancellationToken));
}
