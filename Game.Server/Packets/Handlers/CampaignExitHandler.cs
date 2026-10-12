using com.road.yishi.proto.campaign;
using com.road.yishi.proto.room;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CampaignExit)]
public sealed class CampaignExitHandler(ServerSettings settings, ILogger<CampaignExitHandler> logger) : PlayerPacketHandler<RoomExitMsg>
{
    private const int Left = 1;

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, RoomExitMsg message)
    {
        var mapId = player.Campaign.MapId;

        if (mapId == 0)
        {
            logger.LogDebug("Player {PlayerId} asked to leave a campaign while outside one", player.PlayerId);

            return ValueTask.CompletedTask;
        }

        player.Battle.End();
        player.Campaign.Leave();

        _ = player.SendAsync(Opcode.CampaignExited, new CampaignExitMsg
        {
            Result = Left,
            PlayerId = player.PlayerId,
            ArmyId = player.PlayerId,
            ServerName = settings.ServerName,
        });

        logger.LogInformation("Player {PlayerId} left campaign map {MapId}", player.PlayerId, mapId);

        return ValueTask.CompletedTask;
    }
}
