using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Enums;
using Game.Server.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using CastleEntity = Game.Database.Users.Entities.Castle;

namespace Game.Server.Logic.Creation;

public sealed class PlayerCreator(
    UserDbContext database,
    TemplateCatalog templates,
    TimeProvider clock,
    ILogger<PlayerCreator> logger)
{
    public const int MaxUserNameLength = 64;
    public const int MaxNickNameLength = 32;
    public const int QuestSiteLength = 255;

    public async Task<PlayerCreationResult> CreateAsync(
        string userName,
        string nickName,
        GameRules.StarterKitRules kit,
        CancellationToken cancellationToken)
    {
        userName = userName.Trim();
        nickName = nickName.Trim();

        if (userName.Length is 0 or > MaxUserNameLength)
        {
            return PlayerCreationResult.Failed(PlayerCreationFailure.InvalidUserName);
        }

        if (nickName.Length is 0 or > MaxNickNameLength || nickName.Contains('!'))
        {
            return PlayerCreationResult.Failed(PlayerCreationFailure.InvalidNickName);
        }

        if (await database.Players.AnyAsync(player => player.NickName == nickName, cancellationToken))
        {
            return PlayerCreationResult.Failed(PlayerCreationFailure.NickNameTaken);
        }

        if (await FindFreeCastlePositionAsync(kit, cancellationToken) is not { } position)
        {
            return PlayerCreationResult.Failed(PlayerCreationFailure.NoFreeCastlePosition);
        }

        var account = await database.Accounts.FirstOrDefaultAsync(existing => existing.UserName == userName, cancellationToken)
            ?? database.Accounts.Add(new Account { UserName = userName }).Entity;

        var player = Build(kit, account, nickName, position, clock.GetUtcNow().UtcDateTime);

        database.Players.Add(player);
        await database.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Created player {PlayerId} '{NickName}' for account '{UserName}' at novice {NoviceProcess} with castle at {MapId} ({PosX}, {PosY})",
            player.Id,
            nickName,
            userName,
            kit.NoviceProcess.Value,
            kit.CastleMapId.Value,
            position.PosX,
            position.PosY);

        return new PlayerCreationResult(null, player.Id, position.PosX, position.PosY);
    }

    public async Task CompleteAsync(int playerId, GameRules.StarterKitRules kit, CancellationToken cancellationToken)
    {
        var player = await database.Players
            .Include(player => player.Castle)
            .SingleOrDefaultAsync(player => player.Id == playerId && player.NickName != "", cancellationToken);

        if (player is null || (player.Castle is not null && player.QuestSite.Length == QuestSiteLength))
        {
            return;
        }

        if (player.QuestSite.Length != QuestSiteLength)
        {
            player.QuestSite = player.QuestSite.Length == 0 ? QuestSite(kit.QuestSiteHex.Value) : Padded(player.QuestSite);
        }

        if (player.Castle is null)
        {
            if (await FindFreeCastlePositionAsync(kit, cancellationToken) is not { } position)
            {
                logger.LogWarning("No free castle position on map {MapId} for player {PlayerId}", kit.CastleMapId.Value, playerId);
                return;
            }

            ValidateBuildings(kit);

            var now = clock.GetUtcNow().UtcDateTime;
            player.Castle = NewCastle(kit, player.NickName, position, now);
            player.BuildOrders.AddRange(NewBuildOrders(kit, now));

            logger.LogInformation(
                "Gave player {PlayerId} '{NickName}' a castle at {MapId} ({PosX}, {PosY}) on the first login",
                playerId,
                player.NickName,
                kit.CastleMapId.Value,
                position.PosX,
                position.PosY);
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    internal Player Build(GameRules.StarterKitRules kit, Account account, string nickName, (int PosX, int PosY) position, DateTime now)
    {
        ValidateBuildings(kit);

        return new Player
        {
            Account = account,
            NickName = nickName,
            Sex = kit.Sex.Value,
            Pic = kit.Pic.Value,
            Camp = kit.Camp.Value,
            Job = kit.Job.Value,
            Grades = kit.Grades.Value,
            Gp = kit.Gp.Value,
            GiftToken = kit.GiftToken.Value,
            NoviceProcess = kit.NoviceProcess.Value,
            QuestSite = QuestSite(kit.QuestSiteHex.Value),
            Castle = NewCastle(kit, nickName, position, now),
            BuildOrders = NewBuildOrders(kit, now),
        };
    }

    private async Task<(int PosX, int PosY)?> FindFreeCastlePositionAsync(GameRules.StarterKitRules kit, CancellationToken cancellationToken)
    {
        var occupied = (await database.Castles
                .Where(castle => castle.MapId == kit.CastleMapId.Value)
                .Select(castle => new { castle.PosX, castle.PosY })
                .ToListAsync(cancellationToken))
            .Select(position => (position.PosX, position.PosY))
            .ToHashSet();

        return CastlePositionAllocator.FindFree((kit.CastleOriginX.Value, kit.CastleOriginY.Value), occupied);
    }

    private void ValidateBuildings(GameRules.StarterKitRules kit)
    {
        foreach (var building in kit.Buildings.Value)
        {
            templates.Get<BuildingTempInfo>(building.TemplateId);
        }
    }

    private static CastleEntity NewCastle(GameRules.StarterKitRules kit, string nickName, (int PosX, int PosY) position, DateTime now) => new()
    {
        Name = nickName,
        MapId = kit.CastleMapId.Value,
        PosX = position.PosX,
        PosY = position.PosY,
        Type = kit.CastleType.Value,
        State = kit.CastleState.Value,
        LeftEnergy = kit.CastleLeftEnergy.Value,
        Gold = kit.Gold.Value,
        Crystals = kit.Crystals.Value,
        GoldAccruedAt = now,
        Buildings = kit.Buildings.Value
            .Select(building => new Building
            {
                TemplateId = building.TemplateId,
                Property1 = building.Property1,
                Property2 = building.Property2,
            })
            .ToList(),
    };

    private static List<BuildOrder> NewBuildOrders(GameRules.StarterKitRules kit, DateTime now) =>
        kit.Buildings.Value.Count == 0
            ? []
            :
            [
                new BuildOrder
                {
                    OrderId = 1,
                    OrderType = (int)BuildOrderType.Building,
                    BeginTime = now,
                    NeedTime = 0,
                },
            ];

    private static byte[] Padded(byte[] questSite)
    {
        var padded = new byte[QuestSiteLength];

        questSite.AsSpan(0, Math.Min(questSite.Length, QuestSiteLength)).CopyTo(padded);

        return padded;
    }

    private static byte[] QuestSite(string hex)
    {
        var questSite = new byte[QuestSiteLength];

        Convert.FromHexString(hex).CopyTo(questSite, 0);

        return questSite;
    }
}
