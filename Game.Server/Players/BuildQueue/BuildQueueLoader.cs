using Game.Database.Users;
using Game.Server.Players.Storage;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Players.BuildQueue;

[PlayerLoader(Order = 30)]
public sealed class BuildQueueLoader(UserDbContext database) : IPlayerLoader<PlayerBuildQueue>
{
    public async ValueTask<PlayerBuildQueue?> LoadAsync(int playerId, CancellationToken cancellationToken) =>
        new(await database.BuildOrders
            .AsNoTracking()
            .Where(order => order.PlayerId == playerId)
            .OrderBy(order => order.OrderId)
            .Select(order => new PlayerBuildQueue.Order(order.Id, order.OrderId, order.OrderType, order.BeginTime, order.NeedTime))
            .ToListAsync(cancellationToken));
}
