using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.NodeLock)]
public sealed class CampaignNodeLockHandler(
    CampaignNodes nodes,
    ILogger<CampaignNodeLockHandler> logger) : PlayerPacketHandler<NodeLockReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, NodeLockReqMsg message)
    {
        var campaign = player.Campaign;

        if (!message.Lock
            || campaign.MapId == 0
            || nodes.Of(campaign.MapId).FirstOrDefault(node => node.CampDataId == message.NodeId) is not { } node)
        {
            logger.LogWarning(
                "Player {PlayerId} sent a node lock {Lock} for node {CampDataId} on campaign map {MapId}",
                player.PlayerId,
                message.Lock,
                message.NodeId,
                campaign.MapId);

            return ValueTask.CompletedTask;
        }

        _ = player.SendAsync(Opcode.NpcChase, new NPCChaseMsg
        {
            NodeId = node.NodeId,
            ArmyId = player.PlayerId,
            CurPosX = campaign.PosX,
            CurPosY = campaign.PosY,
        });

        return ValueTask.CompletedTask;
    }
}
