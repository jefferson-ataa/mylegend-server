using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.BuildingInit)]
public sealed class BuildingInitHandler(
    UserDbContext database,
    BuildingCreator creator,
    BuildQueuePackets queuePackets,
    ArmyPackets armyPackets,
    GameRules rules,
    TimeProvider clock) : PlayerPacketHandler<EmptyMessage>
{
    protected override async ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        var created = await creator.CreateMissingAsync(player, rules.Tutorial.InitialCastleBuildings.Value, client.ConnectionAborted);

        if (created.Count > 0)
        {
            _ = player.SendAsync(Opcode.ArmyPawnUpdated, armyPackets.CastlePawns(player));
            _ = player.SendAsync(Opcode.BuildingInfoList, BuildingPackets.Changed(player, created));
        }

        if (player.BuildQueue.All.Any(order => order.OrderType == (int)BuildOrderType.Building))
        {
            return;
        }

        var row = new BuildOrder
        {
            PlayerId = player.PlayerId,
            OrderId = 1,
            OrderType = (int)BuildOrderType.Building,
            BeginTime = clock.GetUtcNow().UtcDateTime,
            NeedTime = 0,
        };

        database.BuildOrders.Add(row);
        await database.SaveChangesAsync(client.ConnectionAborted);

        player.BuildQueue.Add(new PlayerBuildQueue.Order(row.Id, row.OrderId, row.OrderType, row.BeginTime, row.NeedTime));

        _ = player.SendAsync(Opcode.BuildingOrderSend, queuePackets.List(player));
    }
}
