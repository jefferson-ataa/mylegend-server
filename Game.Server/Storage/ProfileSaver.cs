using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Storage;

[PlayerSaver(Order = 0)]
public sealed class ProfileSaver(UserDbContext database) : IPlayerSaver<PlayerProfile>
{
    public Action? Stage(int playerId, PlayerProfile profile)
    {
        database.Attach(new Player
            {
                Id = playerId,
                NickName = profile.NickName,
                Sex = profile.Sex,
                Pic = profile.Pic,
                Camp = profile.Camp,
                Job = profile.Job,
                Grades = profile.Grades,
                Gp = profile.Gp,
                Repute = profile.Repute,
                Point = profile.Point,
                GiftToken = profile.GiftToken,
                GradeProcess = profile.GradeProcess,
                Weary = profile.Weary,
                WearyRechargedAt = profile.WearyRechargedAt,
                WearyLimit = profile.WearyLimit,
                TaxedAt = profile.TaxedAt,
                AlchemyCount = profile.AlchemyCount,
                AlchemyAt = profile.AlchemyAt,
                LeedProcess = profile.LeedProcess,
                LeedProcessAt = profile.LeedProcessAt,
                Strategy = profile.Strategy,
                RefiningSoulCount = profile.RefiningSoulCount,
                RefiningSoulAt = profile.RefiningSoulAt,
                NoviceProcess = profile.NoviceProcess,
                QuestSite = profile.QuestSite.ToArray(),
                LoginState = profile.LoginState,
                FastKey = profile.FastKey,
            })
            .Modified(
                nameof(Player.NickName),
                nameof(Player.Sex),
                nameof(Player.Pic),
                nameof(Player.Camp),
                nameof(Player.Job),
                nameof(Player.Grades),
                nameof(Player.Gp),
                nameof(Player.Repute),
                nameof(Player.Point),
                nameof(Player.GiftToken),
                nameof(Player.GradeProcess),
                nameof(Player.Weary),
                nameof(Player.WearyRechargedAt),
                nameof(Player.WearyLimit),
                nameof(Player.TaxedAt),
                nameof(Player.AlchemyCount),
                nameof(Player.AlchemyAt),
                nameof(Player.LeedProcess),
                nameof(Player.LeedProcessAt),
                nameof(Player.Strategy),
                nameof(Player.RefiningSoulCount),
                nameof(Player.RefiningSoulAt),
                nameof(Player.NoviceProcess),
                nameof(Player.QuestSite),
                nameof(Player.LoginState),
                nameof(Player.FastKey));

        return null;
    }
}
