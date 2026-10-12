using com.road.yishi.proto.consortia;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.InviteInfoList)]
public sealed class InviteInfoListHandler : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        _ = player.SendAsync(Opcode.InviteInfoListed, new ConsortiaUserInviteInfoListRspMsg());

        return ValueTask.CompletedTask;
    }
}
