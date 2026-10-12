using System.Collections.Frozen;
using System.Globalization;
using com.road.yishi.proto.item;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.ItemMove)]
public sealed class ItemMoveHandler(
    TemplateCatalog templates,
    GameRules rules,
    ItemPackets itemPackets,
    ArmyPackets armyPackets,
    LoginPackets loginPackets,
    ILogger<ItemMoveHandler> logger) : PlayerPacketHandler<ItemReqMsg>
{
    private const int EquipmentMasterType = 1;
    private const string AnyJob = "0";
    private const int AnySex = 2;

    private static readonly FrozenDictionary<int, int[]> EquipmentSlots = new Dictionary<int, int[]>
    {
        [101] = [0],
        [103] = [1],
        [104] = [2],
        [106] = [3],
        [107] = [4, 5],
        [108] = [6, 7],
        [109] = [8],
        [110] = [9],
        [112] = [10],
        [111] = [11],
    }.ToFrozenDictionary();

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, ItemReqMsg message)
    {
        var items = player.Items;
        var from = (message.BeginBagType, message.BeginObjId, message.BeginPos);
        var to = (message.EndBagType, message.EndObjId, message.EndPos);
        var moving = items.At(from.BeginBagType, from.BeginObjId, from.BeginPos);
        var displaced = items.At(to.EndBagType, to.EndObjId, to.EndPos);

        if (moving is null
            || moving == displaced
            || !Fits(player, moving, to.EndBagType, to.EndObjId, to.EndPos)
            || displaced is not null && !Fits(player, displaced, from.BeginBagType, from.BeginObjId, from.BeginPos))
        {
            logger.LogWarning(
                "Player {PlayerId} cannot move the item at {From} to {To}",
                player.PlayerId,
                from,
                to);

            return ValueTask.CompletedTask;
        }

        var moved = items.Move(moving.Id, to.EndBagType, to.EndObjId, to.EndPos);
        var swapped = displaced is null ? null : items.Move(displaced.Id, from.BeginBagType, from.BeginObjId, from.BeginPos);

        if (from.BeginBagType == (int)BagType.HeroEquipment || to.EndBagType == (int)BagType.HeroEquipment)
        {
            _ = player.SendAsync(Opcode.PlayerInfo, loginPackets.PlayerInfo(player));
            _ = player.SendAsync(Opcode.ArmySerial, armyPackets.Serial(player));
        }

        var origin = new ItemMovedListMsg();
        origin.Moveds.Add(swapped is null
            ? ItemPackets.Removed(from.BeginBagType, from.BeginObjId, from.BeginPos)
            : itemPackets.Moved(player.PlayerId, swapped, isNew: false));

        var destination = new ItemMovedListMsg();
        destination.Moveds.Add(itemPackets.Moved(player.PlayerId, moved, isNew: false));

        _ = player.SendAsync(Opcode.ItemMoved, origin);
        _ = player.SendAsync(Opcode.ItemMoved, destination);

        logger.LogInformation(
            "Player {PlayerId} moved item {ItemId} from {From} to {To}",
            player.PlayerId,
            moved.Id,
            from,
            to);

        return ValueTask.CompletedTask;
    }

    private bool Fits(GamePlayer player, PlayerItems.Item item, int bagType, int objectId, int pos)
    {
        switch ((BagType)bagType)
        {
            case BagType.General:
                return objectId == 0 && pos >= 0 && pos < rules.Items.GeneralBagSize.Value;

            case BagType.HeroEquipment:
                var template = templates.Get<ItemTempInfo>(item.TemplateId);
                var hero = templates.Get<GameHeroTempInfo>(player.Profile.Pic);

                return objectId == player.PlayerId
                    && template.MasterType == EquipmentMasterType
                    && EquipmentSlots.TryGetValue(template.SonType, out var slots)
                    && slots.Contains(pos)
                    && template.Job.Split(',').Any(job => job == AnyJob || job == hero.Job.ToString(CultureInfo.InvariantCulture))
                    && (template.Sexs == AnySex || template.Sexs == hero.Sexs)
                    && (template.NeedGrades == 0 || player.Profile.Grades >= template.NeedGrades);

            default:
                return false;
        }
    }
}
