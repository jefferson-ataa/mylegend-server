using com.road.yishi.proto.shop;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.ShopHasBuy)]
public sealed class ShopHasBuyHandler : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        _ = player.SendAsync(Opcode.ShopHasBought, new ShopMsg());

        return ValueTask.CompletedTask;
    }
}
