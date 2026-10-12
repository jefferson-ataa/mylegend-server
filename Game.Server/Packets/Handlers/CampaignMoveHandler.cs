using com.road.yishi.proto.worldmap;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CampaignMove)]
public sealed class CampaignMoveHandler(ILogger<CampaignMoveHandler> logger) : PlayerPacketHandler<PosMoveMsg>
{
    private const int PixelsPerTile = 20;

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, PosMoveMsg message)
    {
        var campaign = player.Campaign;

        if (!campaign.IsOn(message.MapId) || message.ArmyId != player.PlayerId || message.Routes.Count == 0)
        {
            logger.LogDebug(
                "Player {PlayerId} moved army {ArmyId} on campaign map {MapId} while on map {CurrentMapId}",
                player.PlayerId,
                message.ArmyId,
                message.MapId,
                campaign.MapId);

            return ValueTask.CompletedTask;
        }

        var last = message.Routes[^1];
        campaign.MoveTo(last.X / PixelsPerTile, last.Y / PixelsPerTile);

        return ValueTask.CompletedTask;
    }
}
