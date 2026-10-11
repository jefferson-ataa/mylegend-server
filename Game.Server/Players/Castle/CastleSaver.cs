using Game.Database.Users;
using Game.Server.Players.Storage;
using CastleEntity = Game.Database.Users.Entities.Castle;

namespace Game.Server.Players.Castle;

[PlayerSaver(Order = 10)]
public sealed class CastleSaver(UserDbContext database) : IPlayerSaver<PlayerCastle>
{
    public Action? Stage(int playerId, PlayerCastle castle)
    {
        database.Attach(new CastleEntity
            {
                Id = castle.CastleId,
                PlayerId = playerId,
                Name = castle.Name,
                MapId = castle.MapId,
                PosX = castle.PosX,
                PosY = castle.PosY,
                TemplateId = castle.TemplateId,
                Type = castle.Type,
                State = castle.State,
                LeftEnergy = castle.LeftEnergy,
                VipType = castle.VipType,
                Gold = castle.Gold,
                Crystals = castle.Crystals,
                GoldAccruedAt = castle.GoldAccruedAt,
            })
            .Modified(
                nameof(CastleEntity.Name),
                nameof(CastleEntity.MapId),
                nameof(CastleEntity.PosX),
                nameof(CastleEntity.PosY),
                nameof(CastleEntity.TemplateId),
                nameof(CastleEntity.Type),
                nameof(CastleEntity.State),
                nameof(CastleEntity.LeftEnergy),
                nameof(CastleEntity.VipType),
                nameof(CastleEntity.Gold),
                nameof(CastleEntity.Crystals),
                nameof(CastleEntity.GoldAccruedAt));

        return null;
    }
}
