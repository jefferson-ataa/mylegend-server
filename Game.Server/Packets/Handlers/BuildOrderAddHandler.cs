using com.road.yishi.proto.building;
using com.road.yishi.proto.player;
using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.BuildOrderAdd)]
public sealed class BuildOrderAddHandler(
    UserDbContext database,
    GameRules rules,
    LoginPackets loginPackets,
    DailyGuide dailyGuide,
    TimeProvider clock,
    ILogger<BuildOrderAddHandler> logger) : PlayerPacketHandler<PayTypeMsg>
{
    private const int BoundFirstPayType = 0;

    protected override async ValueTask HandleAsync(GameClient client, GamePlayer player, PayTypeMsg message)
    {
        var queue = player.BuildQueue;
        var buildingQueues = queue.All.Count(order => order.OrderType == (int)BuildOrderType.Building);

        if (buildingQueues >= rules.BuildQueue.MaxBuildingQueues.Value
            || !player.Profile.SpendDiamonds(rules.BuildQueue.ExtraQueuePrice.Value, message.PayType == BoundFirstPayType))
        {
            logger.LogWarning("Player {PlayerId} cannot buy a building queue ({Queues} already)", player.PlayerId, buildingQueues);
            return;
        }

        var row = new BuildOrder
        {
            PlayerId = player.PlayerId,
            OrderId = queue.All.Select(order => order.OrderId).DefaultIfEmpty(0).Max() + 1,
            OrderType = (int)BuildOrderType.Building,
            BeginTime = clock.GetUtcNow().UtcDateTime,
            NeedTime = 0,
        };

        database.BuildOrders.Add(row);
        await database.SaveChangesAsync(client.ConnectionAborted);

        queue.Add(new PlayerBuildQueue.Order(row.Id, row.OrderId, row.OrderType, row.BeginTime, row.NeedTime));

        _ = player.SendAsync(Opcode.BuildOrderAdded, new OrderInfoMsg { OrderId = row.OrderId, OrderType = row.OrderType, RemainTime = 0 });
        _ = player.SendAsync(Opcode.PlayerInfo, loginPackets.PlayerInfo(player));

        if (dailyGuide.Count(player, LeedType.SpendDiamonds) is { } raised)
        {
            _ = player.SendAsync(Opcode.ChatChannel, raised);
        }

        logger.LogInformation("Player {PlayerId} bought building queue {OrderId}", player.PlayerId, row.OrderId);
    }
}
