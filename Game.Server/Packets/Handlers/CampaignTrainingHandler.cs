using com.road.yishi.proto.novice;
using com.road.yishi.proto.room;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.CampaignTraining)]
public sealed class CampaignTrainingHandler(
    GameRules rules,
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

        _ = player.SendAsync(Opcode.RoomCreated, new RoomCreatedMsg
        {
            CreatedType = createdType,
            Room = new RoomMsg { campaignId = mapId },
        });

        var self = new RoomPlayerMsg
        {
            CurrentRoomIndex = 0,
            HeroId = player.PlayerId,
            PlayerId = player.PlayerId,
            Grades = profile.Grades,
            NickName = profile.NickName,
            TemplateId = profile.Pic,
            Arm = "",
            Cloth = "",
            ArmyId = player.PlayerId,
            FightingCapacity = 0,
            CurPosX = posX,
            CurPosY = posY,
            CampaignId = mapId,
            OnlineState = true,
            ConsortiaId = 0,
            ConsortiaName = "",
            changeshapeId = 0,
            ArmyState = 0,
            TeamId = 0,
            buffertempId = 0,
            Geste = 0,
            HeadId = 0,
            IsVip = false,
            VipType = 0,
            mounttempId = 0,
            MountGrade = 0,
            Wing = "",
            Hat = "",
            FashionArm = "",
            FashionCloth = "",
            Hide = false,
            Appellid = 0,
            FateSkills = "",
            petTemplateId = 0,
            PetQuqlity = 0,
            PetName = "",
            isNoGet = false,
        };

        var enter = new RoomEnterMsg { Result = 1 };
        enter.Players.Add(self);

        _ = player.SendAsync(Opcode.RoomEnter, enter);

        logger.LogInformation(
            "Player {PlayerId} entered the training campaign on map {MapId} at ({PosX}, {PosY})",
            player.PlayerId,
            mapId,
            posX,
            posY);

        return ValueTask.CompletedTask;
    }
}
