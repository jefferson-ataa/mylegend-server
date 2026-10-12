using com.road.yishi.proto.building;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.BuildOrderQuick)]
public sealed class BuildOrderQuickHandler(
    GameRules rules,
    LoginPackets loginPackets,
    DailyGuide dailyGuide,
    TimeProvider clock,
    ILogger<BuildOrderQuickHandler> logger) : PlayerPacketHandler<BuildingReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, BuildingReqMsg message)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var order = player.BuildQueue.All.FirstOrDefault(candidate => candidate.OrderId == message.OrderId);
        var remaining = order?.RemainingSeconds(now) ?? 0;
        var cost = (int)Math.Ceiling(remaining / (double)rules.BuildQueue.QuickSecondsPerDiamond.Value);

        if (order is null
            || remaining <= 0
            || (DiamondPayment)message.Index is not (DiamondPayment.Normal or DiamondPayment.BoundFirst)
            || !player.Profile.SpendDiamonds(cost, (DiamondPayment)message.Index == DiamondPayment.BoundFirst))
        {
            logger.LogWarning(
                "Player {PlayerId} cannot speed up order {OrderId} ({Remaining} s left, payment {Index})",
                player.PlayerId,
                message.OrderId,
                remaining,
                message.Index);

            return ValueTask.CompletedTask;
        }

        player.BuildQueue.Replace(order with { BeginTime = now, NeedTime = 0 });

        var done = new OrderQuickRspMsg();
        done.OrderInfoes.Add(new OrderInfoMsg { OrderId = order.OrderId, OrderType = order.OrderType, RemainTime = 0 });

        _ = player.SendAsync(Opcode.BuildOrderQuickDone, done);
        _ = player.SendAsync(Opcode.PlayerInfo, loginPackets.PlayerInfo(player));

        if (dailyGuide.Count(player, LeedType.SpendDiamonds) is { } raised)
        {
            _ = player.SendAsync(Opcode.ChatChannel, raised);
        }

        logger.LogInformation("Player {PlayerId} sped up order {OrderId} for {Cost} diamonds", player.PlayerId, order.OrderId, cost);

        return ValueTask.CompletedTask;
    }
}
