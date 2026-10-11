using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Microsoft.Extensions.Logging;

namespace Game.Server.Logic;

public sealed class BuildingCreator(
    UserDbContext database,
    TemplateCatalog templates,
    ILogger<BuildingCreator> logger)
{
    private static readonly (BuildingType Type, int PlayerLevel)[] UnlockedByPlayerLevel =
    [
        (BuildingType.Depot, 9),
        (BuildingType.Seminary, 18),
        (BuildingType.Refinery, 24),
    ];

    public async Task<IReadOnlyList<PlayerBuildings.Building>> CreateUnlockedByLevelAsync(GamePlayer player, CancellationToken cancellationToken)
    {
        var created = new List<PlayerBuildings.Building>();

        foreach (var (type, playerLevel) in UnlockedByPlayerLevel)
        {
            if (player.Profile.Grades >= playerLevel && !player.Buildings.Has((int)type, 0))
            {
                await CreateAsync(player, templates.Get<BuildingTempInfo>((int)type * 100 + 1), created, cancellationToken);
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
        };

        database.Buildings.Add(row);
        await database.SaveChangesAsync(cancellationToken);

        var building = new PlayerBuildings.Building(row.Id, row.TemplateId, row.Property1, row.Property2);
        player.Buildings.Add(building);
        created.Add(building);

        logger.LogInformation("Player {PlayerId} received building {BuildingId} with template {TemplateId}", player.PlayerId, row.Id, row.TemplateId);

        await CreateUnlockedByAsync(player, template, created, cancellationToken);
    }
}
