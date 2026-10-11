using Game.Database.Users;
using Game.Server.Players.Storage;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Players.Castle;

[PlayerLoader(Order = 10)]
public sealed class CastleLoader(UserDbContext database) : IPlayerLoader<PlayerCastle>
{
    public async ValueTask<PlayerCastle?> LoadAsync(int playerId, CancellationToken cancellationToken) =>
        await database.Castles
            .AsNoTracking()
            .Where(castle => castle.PlayerId == playerId)
            .Select(castle => new PlayerCastle(
                castle.Id,
                castle.Name,
                castle.MapId,
                castle.PosX,
                castle.PosY,
                castle.TemplateId,
                castle.Type,
                castle.State,
                castle.LeftEnergy,
                castle.VipType,
                castle.Gold,
                castle.Crystals,
                castle.GoldAccruedAt))
            .SingleOrDefaultAsync(cancellationToken);
}
