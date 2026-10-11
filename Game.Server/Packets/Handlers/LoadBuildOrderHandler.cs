using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LoadBuildOrderReq)]
public sealed class LoadBuildOrderHandler(BuildQueuePackets packets) : PacketHandler<EmptyMessage>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, EmptyMessage message)
    {
        if (client.Player is { } player)
        {
            _ = player.SendAsync(Opcode.BuildingOrderSend, packets.List(player));
        }

        return ValueTask.CompletedTask;
    }
}
