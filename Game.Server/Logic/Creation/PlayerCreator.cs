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

        var account = await database.Accounts.FirstOrDefaultAsync(existing => existing.UserName == userName, cancellationToken)
            ?? database.Accounts.Add(new Account { UserName = userName }).Entity;

        var now = clock.GetUtcNow().UtcDateTime;
        var player = Build(kit, account, nickName, now);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        database.Players.Add(player);
        await database.SaveChangesAsync(cancellationToken);

        player.Castle = NewCastle(kit, nickName, player.Id, now);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Created player {PlayerId} '{NickName}' for account '{UserName}' at novice {NoviceProcess} with castle at {MapId} ({PosX}, {PosY})",
            player.Id,
            nickName,
            userName,
            kit.NoviceProcess.Value,
            player.Castle.MapId,
            player.Castle.PosX,
            player.Castle.PosY);

        return new PlayerCreationResult(null, player.Id, player.Castle.PosX, player.Castle.PosY);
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
            ValidateBuildings(kit);

            var now = clock.GetUtcNow().UtcDateTime;
            player.Castle = NewCastle(kit, player.NickName, playerId, now);
            player.BuildOrders.AddRange(NewBuildOrders(kit, now));
            player.Weary = kit.Weary.Value;
            player.WearyRechargedAt = clock.GetLocalNow().DateTime;

            logger.LogInformation(
                "Gave player {PlayerId} '{NickName}' a castle at {MapId} ({PosX}, {PosY}) on the first login",
                playerId,
                player.NickName,
                player.Castle.MapId,
                player.Castle.PosX,
                player.Castle.PosY);
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    internal Player Build(GameRules.StarterKitRules kit, Account account, string nickName, DateTime now)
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
            Weary = kit.Weary.Value,
            WearyRechargedAt = clock.GetLocalNow().DateTime,
            NoviceProcess = kit.NoviceProcess.Value,
            QuestSite = QuestSite(kit.QuestSiteHex.Value),
            BuildOrders = NewBuildOrders(kit, now),
        };
    }

    private void ValidateBuildings(GameRules.StarterKitRules kit)
    {
        foreach (var building in kit.Buildings.Value)
        {
            templates.Get<BuildingTempInfo>(building.TemplateId);
        }
    }

    internal static CastleEntity NewCastle(GameRules.StarterKitRules kit, string nickName, int playerId, DateTime now) => new()
    {
        Name = nickName,
        MapId = kit.CastleMapBase.Value + playerId,
        PosX = kit.CastleOriginX.Value,
        PosY = kit.CastleOriginY.Value,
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
