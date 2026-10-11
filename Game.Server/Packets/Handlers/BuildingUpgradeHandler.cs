using com.road.yishi.proto.building;
using Game.Network.Protocol;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Players.BuildQueue;
using Game.Server.Players.Buildings;
using Game.Server.Players.Castle;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.BuildingUpgrade)]
public sealed class BuildingUpgradeHandler(
    BuildingUpgrader upgrader,
    CastleEconomy economy,
    ILogger<BuildingUpgradeHandler> logger) : PacketHandler<BuildingOptionReqMsg>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, BuildingOptionReqMsg message)
    {
        if (client.Player is not { } player)
        {
            return ValueTask.CompletedTask;
        }

        var result = upgrader.Upgrade(player, message.BuildingId);

        if (result is not { Building: { } building, Order: { } order, ProductionBeforeUpgrade: { } before })
        {
            logger.LogWarning(
                "Player {PlayerId} could not upgrade building {BuildingId}: {Failure}",
                player.PlayerId,
                message.BuildingId,
                result.Failure);

            return ValueTask.CompletedTask;
        }

        _ = player.SendAsync(Opcode.CastleUpdate, CastleEconomy.YieldMessage(player.Castle, before));
        _ = player.SendAsync(Opcode.CastleUpdate, CastleEconomy.YieldMessage(player.Castle, economy.Measure(player.Buildings)));
        _ = player.SendAsync(Opcode.BuildingOrderInfo, BuildQueuePackets.Started(order));
        _ = player.SendAsync(Opcode.BuildingInfoList, BuildingPackets.Changed(player, building));

        return ValueTask.CompletedTask;
    }
}
