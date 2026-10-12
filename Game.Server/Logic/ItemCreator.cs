using System.Globalization;
using Game.Database.Templates.Entities;
using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Game.Server.Logic;

public sealed class ItemCreator(UserDbContext database, GameRules rules, Random random, ILogger<ItemCreator> logger)
{
    private const int EquipmentMasterType = 1;
    private const int RandomSkillBase = 70000;
    private const int RandomSkillTypeStep = 100;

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
            RandomSkill1 = RandomSkill(template),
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

    internal int RandomSkill(ItemTempInfo template)
    {
        if (int.TryParse(template.DefaultSkill, NumberStyles.None, CultureInfo.InvariantCulture, out var skill))
        {
            return skill;
        }

        if (template.MasterType != EquipmentMasterType || template.RandomSkillCount <= 0)
        {
            return 0;
        }

        var types = rules.Items.RandomSkillAttributeTypes.Value;
        var levels = rules.Items.RandomSkillLevels.Value;

        return RandomSkillBase + types[random.Next(types.Count)] * RandomSkillTypeStep + levels[random.Next(levels.Count)];
    }
}
