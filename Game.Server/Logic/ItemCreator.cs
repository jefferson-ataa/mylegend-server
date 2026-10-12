using System.Globalization;
using Game.Database.Templates.Entities;
using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Game.Server.Logic;

public sealed class ItemCreator(UserDbContext database, GameRules rules, ILogger<ItemCreator> logger)
{
    public async Task<PlayerItems.Item?> CreateInBagAsync(
        GamePlayer player,
        ItemTempInfo template,
        int count,
        bool bind,
        CancellationToken cancellationToken)
    {
        if (player.Items.FreePosition(BagType.General, rules.Items.GeneralBagSize.Value) is not { } pos)
        {
            logger.LogWarning("Player {PlayerId} has no room in the bag for item {TemplateId}", player.PlayerId, template.TemplateId);

            return null;
        }

        var row = new Item
        {
            PlayerId = player.PlayerId,
            TemplateId = template.TemplateId,
            BagType = (int)BagType.General,
            Pos = pos,
            Count = count,
            Bind = bind,
            RandomSkill1 = int.TryParse(template.DefaultSkill, NumberStyles.None, CultureInfo.InvariantCulture, out var skill) ? skill : 0,
        };

        database.Items.Add(row);
        await database.SaveChangesAsync(cancellationToken);

        var item = new PlayerItems.Item(row.Id, row.TemplateId, row.BagType, row.ObjectId, row.Pos, row.Count, row.Bind, row.RandomSkill1);
        player.Items.Add(item);

        logger.LogInformation(
            "Player {PlayerId} received item {ItemId} with template {TemplateId} in bag position {Pos}",
            player.PlayerId,
            item.Id,
            item.TemplateId,
            item.Pos);

        return item;
    }
}
