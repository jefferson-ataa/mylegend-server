using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Database.Users;
using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using CastleEntity = Game.Database.Users.Entities.Castle;

namespace Game.Server.Players.Creation;

public sealed class PlayerCreator(UserDbContext database, TemplateCatalog templates, TimeProvider clock, ILogger<PlayerCreator> logger)
{
    public const int MaxUserNameLength = 64;
    public const int MaxNickNameLength = 32;

    public async Task<PlayerCreationResult> CreateAsync(string userName, string nickName, CancellationToken cancellationToken)
    {
        userName = userName.Trim();
        nickName = nickName.Trim();

        if (userName.Length is 0 or > MaxUserNameLength)
        {
            return PlayerCreationResult.Failed(PlayerCreationResult.FailureReason.InvalidUserName);
        }

        if (nickName.Length is 0 or > MaxNickNameLength || nickName.Contains('!'))
        {
            return PlayerCreationResult.Failed(PlayerCreationResult.FailureReason.InvalidNickName);
        }

        if (await database.Players.AnyAsync(player => player.NickName == nickName, cancellationToken))
        {
            return PlayerCreationResult.Failed(PlayerCreationResult.FailureReason.NickNameTaken);
        }

        var occupied = (await database.Castles
                .Where(castle => castle.MapId == StarterKit.CastleMapId)
                .Select(castle => new { castle.PosX, castle.PosY })
                .ToListAsync(cancellationToken))
            .Select(position => (position.PosX, position.PosY))
            .ToHashSet();

        if (CastlePositionAllocator.FindFree(StarterKit.CastleOrigin, occupied) is not { } position)
        {
            return PlayerCreationResult.Failed(PlayerCreationResult.FailureReason.NoFreeCastlePosition);
        }

        var account = await database.Accounts.FirstOrDefaultAsync(existing => existing.UserName == userName, cancellationToken)
            ?? database.Accounts.Add(new Account { UserName = userName }).Entity;

        var player = Build(account, nickName, position, clock.GetUtcNow().UtcDateTime);

        database.Players.Add(player);
        await database.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Created player {PlayerId} '{NickName}' for account '{UserName}' with castle at {MapId} ({PosX}, {PosY})",
            player.Id,
            nickName,
            userName,
            StarterKit.CastleMapId,
            position.PosX,
            position.PosY);

        return new PlayerCreationResult(null, player.Id, position.PosX, position.PosY);
    }

    internal Player Build(Account account, string nickName, (int PosX, int PosY) position, DateTime now)
    {
        foreach (var building in StarterKit.Buildings)
        {
            templates.Get<BuildingTempInfo>(building.TemplateId);
        }

        return new Player
        {
            Account = account,
            NickName = nickName,
            Sex = StarterKit.Sex,
            Pic = StarterKit.Pic,
            Camp = StarterKit.Camp,
            Job = StarterKit.Job,
            Grades = StarterKit.Grades,
            Gp = StarterKit.Gp,
            GiftToken = StarterKit.GiftToken,
            NoviceProcess = StarterKit.NoviceProcess,
            QuestSite = StarterKit.CreateQuestSite(),
            Castle = new CastleEntity
            {
                Name = nickName,
                MapId = StarterKit.CastleMapId,
                PosX = position.PosX,
                PosY = position.PosY,
                Type = StarterKit.CastleType,
                State = StarterKit.CastleState,
                LeftEnergy = StarterKit.CastleLeftEnergy,
                Gold = StarterKit.CastleGold,
                Crystals = StarterKit.CastleCrystals,
                GoldAccruedAt = now,
                Buildings = StarterKit.Buildings
                    .Select(building => new Building
                    {
                        TemplateId = building.TemplateId,
                        Property1 = building.Property1,
                        Property2 = building.Property2,
                    })
                    .ToList(),
            },
            BuildOrders =
            [
                new BuildOrder
                {
                    OrderId = StarterKit.FirstBuildOrderId,
                    OrderType = StarterKit.FirstBuildOrderType,
                    BeginTime = now,
                    NeedTime = 0,
                },
            ],
        };
    }
}
