using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CampaignArrive)]
public sealed class CampaignArriveHandler(
    CampaignScripts scripts,
    CampaignScriptPackets scriptPackets,
    ILogger<CampaignArriveHandler> logger) : PlayerPacketHandler<CampaignReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, CampaignReqMsg message)
    {
        var campaign = player.Campaign;

        if (scripts.Find(campaign.MapId, message.ParaInt1) is not { } node)
        {
            logger.LogDebug(
                "Player {PlayerId} arrived at node {CampDataId}, which has no script on campaign map {MapId}",
                player.PlayerId,
                message.ParaInt1,
                campaign.MapId);

            return ValueTask.CompletedTask;
        }

        if (campaign.TakeStep(node, CampaignTrigger.Arrive) is { } step)
        {
            scriptPackets.Send(player, node.CampDataId, step.Actions);
        }

        return ValueTask.CompletedTask;
    }
}
