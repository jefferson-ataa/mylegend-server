using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LoadBuildOrderReq)]
public sealed class LoadBuildOrderHandler(BuildQueuePackets packets) : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        _ = player.SendAsync(Opcode.BuildingOrderSend, packets.List(player));

        return ValueTask.CompletedTask;
    }
}
