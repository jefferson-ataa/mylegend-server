using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CampaignFinishReq)]
public sealed class CampaignFinishHandler(ILogger<CampaignFinishHandler> logger) : PlayerPacketHandler<CampaignReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, CampaignReqMsg message)
    {
        var campaign = player.Campaign;

        if (!campaign.Completed)
        {
            logger.LogWarning("Player {PlayerId} asked to finish campaign map {MapId}, which they have not completed", player.PlayerId, campaign.MapId);
            return ValueTask.CompletedTask;
        }

        logger.LogInformation("Player {PlayerId} left the completed campaign {CampaignId}", player.PlayerId, campaign.CampaignId);

        campaign.Leave();
        _ = player.SendAsync(Opcode.CampaignFinish, new EmptyMessage());

        return ValueTask.CompletedTask;
    }
}
