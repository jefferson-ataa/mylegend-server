using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.GameObjects;

namespace Game.Server.Storage;

[PlayerSaver(Order = 70)]
public sealed class ItemsSaver(UserDbContext database) : IPlayerSaver<PlayerItems>
{
    public Action? Stage(int playerId, PlayerItems items)
    {
        foreach (var item in items.All)
        {
            database.Attach(new Item
                {
                    Id = item.Id,
                    BagType = item.BagType,
                    ObjectId = item.ObjectId,
                    Pos = item.Pos,
                    Count = item.Count,
                })
                .Modified(nameof(Item.BagType), nameof(Item.ObjectId), nameof(Item.Pos), nameof(Item.Count));
        }

        var deleted = items.Removed.ToList();

        foreach (var itemId in deleted)
        {
            database.Items.Remove(new Item { Id = itemId });
        }

        return deleted.Count == 0 ? null : () => items.MarkDeleted(deleted);
    }
}
