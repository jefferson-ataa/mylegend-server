using Game.Database.Users;
using Game.Server.GameObjects;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Storage;

[PlayerLoader(Order = 0)]
public sealed class ProfileLoader(UserDbContext database) : IPlayerLoader<PlayerProfile>
{
    public async ValueTask<PlayerProfile?> LoadAsync(int playerId, CancellationToken cancellationToken) =>
        await database.Players
            .AsNoTracking()
            .Where(player => player.Id == playerId)
            .Select(player => new PlayerProfile(
                player.NickName,
                player.Sex,
                player.Pic,
                player.Camp,
                player.Job,
                player.Grades,
                player.Gp,
                player.Repute,
                player.Point,
                player.GiftToken,
                player.NoviceProcess,
                player.QuestSite,
                player.LoginState,
                player.FastKey,
                player.GradeProcess,
                player.Weary,
                player.WearyRechargedAt,
                player.WearyLimit,
                player.TaxedAt,
                player.AlchemyCount,
                player.AlchemyAt,
                player.LeedProcess,
                player.LeedProcessAt,
                player.Strategy,
                player.RefiningSoulCount,
                player.RefiningSoulAt))
            .SingleOrDefaultAsync(cancellationToken);
}
