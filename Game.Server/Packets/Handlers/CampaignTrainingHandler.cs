using com.road.yishi.proto.novice;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CampaignTraining)]
public sealed class CampaignTrainingHandler(
    GameRules rules,
    CampaignPackets campaignPackets,
    ILogger<CampaignTrainingHandler> logger) : PlayerPacketHandler<NoviceReqMsgMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, NoviceReqMsgMsg message)
    {
        var training = rules.TrainingCampaign;
        var profile = player.Profile;

        if (message.Type != (int)NoviceRequestType.TrainingCampaign || profile.NoviceProcess > training.MaxNoviceProcess.Value)
        {
            logger.LogWarning(
                "Player {PlayerId} asked for the training campaign with type {Type} at tutorial step {NoviceProcess}",
                player.PlayerId,
                message.Type,
                profile.NoviceProcess);

            return ValueTask.CompletedTask;
        }

        var onSecondMap = profile.NoviceProcess >= training.SecondMapFromNoviceProcess.Value;
        var (mapId, createdType, posX, posY) = onSecondMap
            ? (training.SecondMapId.Value, training.SecondMapRoomCreatedType.Value, training.SecondMapStartX.Value, training.SecondMapStartY.Value)
            : (training.FirstMapId.Value, training.FirstMapRoomCreatedType.Value, training.FirstMapStartX.Value, training.FirstMapStartY.Value);

        player.Campaign.Enter(mapId, posX, posY);

        _ = player.SendAsync(Opcode.RoomCreated, CampaignPackets.RoomCreated(createdType, mapId));
        _ = player.SendAsync(Opcode.RoomEnter, CampaignPackets.RoomEnter(player, mapId, posX, posY));
        _ = player.SendAsync(Opcode.CampaignNodeList, campaignPackets.NodeList(mapId));

        logger.LogInformation(
            "Player {PlayerId} entered the training campaign on map {MapId} at ({PosX}, {PosY})",
            player.PlayerId,
            mapId,
            posX,
            posY);

        return ValueTask.CompletedTask;
    }
}
