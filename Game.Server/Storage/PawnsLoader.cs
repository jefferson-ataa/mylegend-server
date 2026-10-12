using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Database.Users;
using Game.Server.GameObjects;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Storage;

[PlayerLoader(Order = 50)]
public sealed class PawnsLoader(UserDbContext database, TemplateCatalog templates) : IPlayerLoader<PlayerPawns>
{
    public async ValueTask<PlayerPawns?> LoadAsync(int playerId, CancellationToken cancellationToken)
    {
        var rows = await database.Pawns
            .AsNoTracking()
            .Where(pawn => pawn.PlayerId == playerId)
            .OrderBy(pawn => pawn.SonType)
            .ToListAsync(cancellationToken);

        return new PlayerPawns(rows.Select(row => new PlayerPawns.Pawn(
            row.SonType,
            row.TemplateId,
            row.OwnPawns,
            templates.Get<PawnTempInfo>(row.TemplateId).NeedPopulation,
            row.InArmy)));
    }
}
