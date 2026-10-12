using System.Globalization;
using com.road.yishi.proto.building;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public sealed class BuildQueuePackets(TimeProvider clock)
{
    public BuildOrderList List(GamePlayer player)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var message = new BuildOrderList();

        message.BuildOrders.AddRange(player.BuildQueue.All.Select(order => ProtoPresence.MarkAll(new OrderInfoMsg
        {
            OrderId = order.OrderId,
            OrderType = order.OrderType,
            RemainTime = order.RemainingSeconds(now),
            UserId = player.PlayerId,
            BeginTime = Format(order.BeginTime),
            NeedTime = order.NeedTime,
        })));

        return message;
    }

    public static OrderInfoMsg Added(PlayerBuildQueue.Order order) =>
        new()
        {
            OrderId = order.OrderId,
            OrderType = order.OrderType,
            RemainTime = 0,
        };

    public static void SendAddedSince(GamePlayer player, int known)
    {
        foreach (var order in player.BuildQueue.All.Skip(known))
        {
            _ = player.SendAsync(Opcode.BuildOrderAdded, Added(order));
        }
    }

    public static OrderInfoMsg Started(PlayerBuildQueue.Order order) =>
        new()
        {
            OrderId = order.OrderId,
            OrderType = order.OrderType,
            RemainTime = order.NeedTime,
        };

    private string Format(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), clock.LocalTimeZone)
            .ToString(ServerSettings.DateFormat, CultureInfo.InvariantCulture);
}
