using com.road.yishi.proto.novice;
using com.road.yishi.proto.room;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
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
    TemplateCatalog templates,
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
        var map = templates.Get<MapInfo>(onSecondMap ? training.SecondMapId.Value : training.FirstMapId.Value);
        var campaign = templates.Get<CampaignInfo>(map.CampaignId);
        var (posX, posY) = onSecondMap
            ? (training.SecondMapStartX.Value, training.SecondMapStartY.Value)
            : (training.FirstMapStartX.Value, training.FirstMapStartY.Value);

        _ = player.SendAsync(Opcode.RoomCreated, ProtoPresence.MarkAll(new RoomCreatedMsg
        {
            CreatedType = training.RoomCreatedType.Value,
            Room = new RoomMsg
            {
                RoomId = player.PlayerId,
                campaignId = map.Id,
                MasterId = player.PlayerId,
                Name = map.MapName,
                Count = 1,
                Capacity = campaign.Capacity,
            },
        }));

        var self = new RoomPlayerMsg
        {
            RoomId = player.PlayerId,
            Count = 1,
            HeroId = player.PlayerId,
            PlayerId = player.PlayerId,
            Grades = profile.Grades,
            NickName = profile.NickName,
            Sex = profile.Sex,
            TemplateId = profile.Pic,
            HeadId = profile.Pic,
            ArmyId = player.PlayerId,
            CurPosX = posX,
            CurPosY = posY,
            CampaignId = map.Id,
            OnlineState = true,
            Arm = "",
            Cloth = "",
            Hat = "",
            FashionArm = "",
            FashionCloth = "",
            ConsortiaName = "",
            FateSkills = "",
        };

        var enter = new RoomEnterMsg { Result = 1 };
        enter.Players.Add(self);

        _ = player.SendAsync(Opcode.RoomEnter, enter);

        logger.LogInformation(
            "Player {PlayerId} entered the training campaign on map {MapId} at ({PosX}, {PosY})",
            player.PlayerId,
            map.Id,
            posX,
            posY);

        return ValueTask.CompletedTask;
    }
}
