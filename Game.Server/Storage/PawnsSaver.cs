using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Storage;

[PlayerSaver(Order = 50)]
public sealed class PawnsSaver(UserDbContext database) : IPlayerSaver<PlayerPawns>
{
    public Action? Stage(int playerId, PlayerPawns pawns)
    {
        var inserted = new List<int>();

        foreach (var pawn in pawns.All)
        {
            var row = new Pawn
            {
                PlayerId = playerId,
                SonType = pawn.SonType,
                TemplateId = pawn.TemplateId,
                OwnPawns = pawn.OwnPawns,
                InArmy = pawn.InArmy,
            };

            if (pawns.IsStored(pawn.SonType))
            {
                database.Attach(row).Modified(nameof(Pawn.TemplateId), nameof(Pawn.OwnPawns), nameof(Pawn.InArmy));
            }
            else
            {
                database.Pawns.Add(row);
                inserted.Add(pawn.SonType);
            }
        }

        return inserted.Count == 0 ? null : () => pawns.MarkStored(inserted);
    }
}
