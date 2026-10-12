using com.road.yishi.proto.item;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public sealed class ItemPackets(GameRules rules)
{
    private const int NoGem = -1;

    public IEnumerable<ItemMovedListMsg> Login(GamePlayer player)
    {
        var items = player.Items.All;
        var general = items.Where(item => item.BagType == (int)BagType.General).OrderBy(item => item.Pos).ToList();
        var others = items
            .Where(item => item.BagType != (int)BagType.General)
            .OrderBy(item => item.BagType)
            .ThenBy(item => item.ObjectId)
            .ThenBy(item => item.Pos)
            .ToList();

        foreach (var group in new[] { general, others }.Where(group => group.Count > 0))
        {
            var message = new ItemMovedListMsg();
            message.Moveds.AddRange(group.Select(item => Moved(player.PlayerId, item, isNew: false)));

            yield return message;
        }
    }

    public static ItemMoveUpdateMsg Removed(int bagType, int objectId, int pos) => new()
    {
        ChangeType = bagType,
        ChangeObjId = objectId,
        ChangePos = pos,
    };

    public ItemMoveUpdateMsg Moved(int playerId, PlayerItems.Item item, bool isNew) => new()
    {
        ChangeType = item.BagType,
        ChangeObjId = item.ObjectId,
        ChangePos = item.Pos,
        Item = Info(playerId, item, isNew),
    };

    public ItemInfoMsg Info(int playerId, PlayerItems.Item item, bool isNew) => new()
    {
        Id = item.Id,
        TemplateId = item.TemplateId,
        Pos = item.Pos,
        Exist = true,
        ObjectId = item.ObjectId,
        BagType = item.BagType,
        Bind = item.Bind,
        Used = false,
        ValidDate = 0,
        BeginDate = rules.Items.BeginDate.Value,
        Count = item.Count,
        StrengthenGrade = 0,
        Join1 = NoGem,
        Join2 = NoGem,
        Join3 = NoGem,
        Join4 = NoGem,
        RandomSkill1 = item.RandomSkill1,
        RandomSkill2 = 0,
        RandomSkill3 = 0,
        RandomSkill4 = 0,
        RandomSkill5 = 0,
        IsNew = isNew,
        UserId = playerId,
        Property1 = string.Empty,
        IsLocked = false,
    };
}
