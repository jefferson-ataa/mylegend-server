using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.MountAvatarList)]
public sealed class MountAvatarListHandler : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        _ = player.SendAsync(Opcode.MountAvatarListed, new MountAvatarMsg { soulScore = 0 });

        return ValueTask.CompletedTask;
    }
}
