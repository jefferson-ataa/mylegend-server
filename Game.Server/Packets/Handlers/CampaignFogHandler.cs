using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CampaignFogData)]
public sealed class CampaignFogHandler(ILogger<CampaignFogHandler> logger) : PlayerPacketHandler<CampaignFogDataListReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, CampaignFogDataListReqMsg message)
    {
        if (player.Campaign.MapId == 0)
        {
            logger.LogWarning("Player {PlayerId} uncovered fog outside a campaign", player.PlayerId);
            return ValueTask.CompletedTask;
        }

        var updated = new CampaignFogUpdateMsg();
        updated.FogUpdates.AddRange(message.DataLists
            .Where(cell => cell.Index >= 0)
            .Select(cell => new FogUpdateMsg { Index = cell.Index, FogByte = cell.FogByte }));

        _ = player.SendAsync(Opcode.CampaignFogUpdate, updated);

        return ValueTask.CompletedTask;
    }
}
