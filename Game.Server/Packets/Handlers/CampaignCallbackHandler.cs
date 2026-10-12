using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CampaignCallback)]
public sealed class CampaignCallbackHandler(
    CampaignScripts scripts,
    CampaignScriptPackets scriptPackets,
    ILogger<CampaignCallbackHandler> logger) : PlayerPacketHandler<CallBackReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, CallBackReqMsg message)
    {
        var campaign = player.Campaign;

        if (scripts.Find(campaign.MapId, message.NodeId) is not { } node
            || campaign.TakeStep(node, CampaignTrigger.Callback, message.MapId) is not { } step)
        {
            logger.LogDebug(
                "Player {PlayerId} sent callback {Script} command {Command} for node {CampDataId} with no step waiting for it on campaign map {MapId}",
                player.PlayerId,
                message.MapId,
                message.Cmd,
                message.NodeId,
                campaign.MapId);

            return ValueTask.CompletedTask;
        }

        scriptPackets.Send(player, node.CampDataId, step.Actions);

        return ValueTask.CompletedTask;
    }
}
