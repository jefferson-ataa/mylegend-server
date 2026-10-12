using Game.Database.Users;
using Game.Server.GameObjects;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Storage;

[PlayerLoader(Order = 70)]
public sealed class ItemsLoader(UserDbContext database) : IPlayerLoader<PlayerItems>
{
    public async ValueTask<PlayerItems?> LoadAsync(int playerId, CancellationToken cancellationToken) =>
        new(await database.Items
            .AsNoTracking()
            .Where(item => item.PlayerId == playerId)
            .OrderBy(item => item.Id)
            .Select(item => new PlayerItems.Item(
                item.Id,
                item.TemplateId,
                item.BagType,
                item.ObjectId,
                item.Pos,
                item.Count,
                item.Bind,
                item.RandomSkill1))
            .ToListAsync(cancellationToken));
}
