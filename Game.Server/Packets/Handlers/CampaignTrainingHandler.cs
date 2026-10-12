using com.road.yishi.proto.campaign;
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
    CampaignNodes campaignNodes,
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
        _ = player.SendAsync(Opcode.CampaignNodeList, NodeList(campaignNodes.Of(mapId)));

        logger.LogInformation(
            "Player {PlayerId} entered the training campaign on map {MapId} at ({PosX}, {PosY})",
            player.PlayerId,
            mapId,
            posX,
            posY);

        return ValueTask.CompletedTask;
    }

    internal static CampaignNodeListMsg NodeList(IEnumerable<CampaignNodes.Node> nodes)
    {
        var list = new CampaignNodeListMsg();

        list.Nodes.AddRange(nodes.Select(node => new CampaignNodeMsg
        {
            NodeId = node.NodeId,
            CampDataId = node.CampDataId,
            NodeName = node.NodeName,
            MasterType = node.MasterType,
            SonType = node.SonType,
            PreNodeIds = node.PreNodeIds,
            NextNodeIds = node.NextNodeIds,
            State = node.State,
            RefreshSpeed = node.RefreshSpeed,
            PosX = node.PosX,
            PosY = node.PosY,
            CurX = node.CurX,
            CurY = node.CurY,
            Level = node.Level,
            StyleType = node.StyleType,
            AttackTypes = node.AttackTypes,
            NameColor = node.NameColor,
            SizeType = node.SizeType,
            Toward = node.Toward,
            Resource = node.Resource,
            ResetX = node.ResetX,
            ResetY = node.ResetY,
            FixX = node.FixX,
            FixY = node.FixY,
            herotempId = node.HeroTemplateId,
            HandlerRange = node.HandlerRange,
            FightCapaity = node.FightCapacity,
            Param1 = node.Param1,
            Param2 = node.Param2,
            Param3 = node.Param3,
            Param4 = node.Param4,
            Param5 = node.Param5,
        }));

        return list;
    }
}
