using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Players.Storage;

namespace Game.Server.Players.BuildQueue;

[PlayerSaver(Order = 30)]
public sealed class BuildQueueSaver(UserDbContext database) : IPlayerSaver<PlayerBuildQueue>
{
    public Action? Stage(int playerId, PlayerBuildQueue buildQueue)
    {
        foreach (var order in buildQueue.All)
        {
            database.Attach(new BuildOrder
                {
                    Id = order.Id,
                    PlayerId = playerId,
                    OrderId = order.OrderId,
                    OrderType = order.OrderType,
                    BeginTime = order.BeginTime,
                    NeedTime = order.NeedTime,
                })
                .Modified(nameof(BuildOrder.OrderType), nameof(BuildOrder.BeginTime), nameof(BuildOrder.NeedTime));
        }

        return null;
    }
}
