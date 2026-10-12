using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Game.Server.Logic;

public sealed class BuildingCreator(
    UserDbContext database,
    TemplateCatalog templates,
    GameRules rules,
    TimeProvider clock,
    ILogger<BuildingCreator> logger)
{
    public async Task<IReadOnlyList<PlayerBuildings.Building>> CreateUnlockedByLevelAsync(GamePlayer player, CancellationToken cancellationToken)
    {
        var unlocks = rules.BuildingUnlocks;
        (BuildingType Type, int PlayerLevel)[] unlockedByLevel =
        [
            (BuildingType.Depot, unlocks.DepotPlayerLevel.Value),
            (BuildingType.Seminary, unlocks.SeminaryPlayerLevel.Value),
            (BuildingType.Refinery, unlocks.RefineryPlayerLevel.Value),
        ];

        var created = new List<PlayerBuildings.Building>();

        foreach (var (type, playerLevel) in unlockedByLevel)
        {
            if (player.Profile.Grades >= playerLevel && !player.Buildings.Has((int)type, 0))
            {
                await CreateAsync(player, templates.Get<BuildingTempInfo>((int)type * 100 + 1), created, cancellationToken);
            }
        }

        return created;
    }

    public async Task<IReadOnlyList<PlayerBuildings.Building>> CreateMissingAsync(
        GamePlayer player,
        IEnumerable<int> templateIds,
        CancellationToken cancellationToken)
    {
        var created = new List<PlayerBuildings.Building>();

        foreach (var templateId in templateIds)
        {
            var template = templates.Get<BuildingTempInfo>(templateId);

            if (!player.Buildings.Has(template.SonType, 0))
            {
                await CreateAsync(player, template, created, cancellationToken);
            }
        }

        return created;
    }

    public async Task<IReadOnlyList<PlayerBuildings.Building>> CreateUnlockedByAsync(
        GamePlayer player,
        BuildingTempInfo reached,
        CancellationToken cancellationToken)
    {
        var created = new List<PlayerBuildings.Building>();

        await CreateUnlockedByAsync(player, reached, created, cancellationToken);

        return created;
    }

    private async Task CreateUnlockedByAsync(
        GamePlayer player,
        BuildingTempInfo reached,
        List<PlayerBuildings.Building> created,
        CancellationToken cancellationToken)
    {
        if (reached.NextTemplateId != 0
            && templates.Find<BuildingTempInfo>(reached.NextTemplateId) is { } unlocked
            && !player.Buildings.Has(unlocked.SonType, 0))
        {
            await CreateAsync(player, unlocked, created, cancellationToken);
        }
    }

    public static bool OpensTechnologyQueue(IEnumerable<PlayerBuildings.Building> created) =>
        created.Any(building => building.SonType == (int)BuildingType.Seminary);

    private async Task AddTechnologyQueueAsync(GamePlayer player, CancellationToken cancellationToken)
    {
        if (player.BuildQueue.All.Any(order => order.OrderType == (int)BuildOrderType.Technology))
        {
            return;
        }

        var row = new BuildOrder
        {
            PlayerId = player.PlayerId,
            OrderId = player.BuildQueue.All.Select(order => order.OrderId).DefaultIfEmpty(0).Max() + 1,
            OrderType = (int)BuildOrderType.Technology,
            BeginTime = clock.GetUtcNow().UtcDateTime,
            NeedTime = 0,
        };

        database.BuildOrders.Add(row);
        await database.SaveChangesAsync(cancellationToken);

        player.BuildQueue.Add(new PlayerBuildQueue.Order(row.Id, row.OrderId, row.OrderType, row.BeginTime, row.NeedTime));

        logger.LogInformation("Player {PlayerId} received the technology queue {OrderId}", player.PlayerId, row.OrderId);
    }

    private async Task CreateAsync(
        GamePlayer player,
        BuildingTempInfo template,
        List<PlayerBuildings.Building> created,
        CancellationToken cancellationToken)
    {
        var row = new Building
        {
            CastleId = player.Castle.CastleId,
            TemplateId = template.TemplateId,
            Property1 = rules.BuildingUnlocks.NewBuildingProperty1.Value,
            Property2 = rules.BuildingUnlocks.NewBuildingProperty2.Value,
        };

        database.Buildings.Add(row);
        await database.SaveChangesAsync(cancellationToken);

        var building = new PlayerBuildings.Building(row.Id, row.TemplateId, row.Property1, row.Property2);
        player.Buildings.Add(building);
        created.Add(building);

        if (building.SonType == (int)BuildingType.Seminary)
        {
            await AddTechnologyQueueAsync(player, cancellationToken);
        }

        logger.LogInformation("Player {PlayerId} received building {BuildingId} with template {TemplateId}", player.PlayerId, row.Id, row.TemplateId);

        await CreateUnlockedByAsync(player, template, created, cancellationToken);
    }
}
