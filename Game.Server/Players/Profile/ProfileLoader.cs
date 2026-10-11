using Game.Database.Users;
using Game.Server.Players.Storage;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Players.Profile;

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
                player.LoginState))
            .SingleOrDefaultAsync(cancellationToken);
}
