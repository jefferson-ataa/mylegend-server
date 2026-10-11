using com.road.yishi.proto.army;
using com.road.yishi.proto.building;
using com.road.yishi.proto.farm;
using com.road.yishi.proto.player;
using com.road.yishi.proto.simple;
using Game.Network.Clients;
using Game.Network.Protocol;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Fake;

[FakePacket(Opcode.PlayerDataMsg)]
public sealed class FakePlayerDataRequestHandler(ILogger<FakePlayerDataRequestHandler> logger) : PacketHandler<PlayerDataMsg>
{
    private const int PlayerId = 1001;
    private const string NickName = "Jogador";
    private const int Sex = 1;
    private const int Pic = 1;
    private const int Grades = 80;
    private const int CastleId = 1;
    private const int MapId = 1;
    private const int CastlePosX = 10;
    private const int CastlePosY = 10;
    private const int CastleTemplateId = 1;
    private const string CastleName = "Castelo";
    private const int LeftEnergy = 100;

    public override ValueTask HandleAsync(GameClient client, PacketHeader header, PlayerDataMsg message)
    {
        if (client.Player is not { } player)
        {
            logger.LogWarning("[FAKE MODE] Ignoring loginDataReq from client {ClientId} before LoginReqMsg", client.Id);

            return ValueTask.CompletedTask;
        }

        if (player.LoginDataSent)
        {
            logger.LogWarning(
                "[FAKE MODE] Ignoring repeated loginDataReq from client {ClientId} - init data already sent",
                client.Id);

            return ValueTask.CompletedTask;
        }

        player.LoginDataSent = true;

        SendInitData(client);

        logger.LogWarning("[FAKE MODE] Sent 10 fabricated init packets and LoginStateMsg to client {ClientId}", client.Id);

        return ValueTask.CompletedTask;
    }

    private static void SendInitData(BaseClient client)
    {
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        _ = client.SendAsync(Opcode.SystemPropertyMsg, new SystemPropertyMsg
        {
            SysCurtime = now,
            sysstarTime = now,
        });

        _ = client.SendAsync(Opcode.VersionMsg, new VersionMsg
        {
            OpenVersion = false,
            VersionId = 0,
            OpenStory = false,
            Module = 0,
        });

        _ = client.SendAsync(Opcode.PlayerAASRefreshMsg, new PlayerAASRefreshMsg
        {
            aasOnlineTime = 0,
            isCloseAAS = true,
            sysSwitch = false,
        });

        _ = client.SendAsync(Opcode.ChallengeCoolTimeMsg, new ChallengeCoolTimeMsg
        {
            LeftTime = 0,
            ChallengeCount = 0,
            TotalCount = 5,
            Type = 2,
            totalbuyCount = 0,
        });

        _ = client.SendAsync(Opcode.SNSInfoMsg, new SNSInfoMsg
        {
            Id = PlayerId,
            UserId = PlayerId,
            Nickname = NickName,
            SignDesc = "",
            Sex = Sex,
            HeadId = Pic,
        });

        _ = client.SendAsync(Opcode.BaseCastleMsg, new BaseCastleMsg
        {
            Id = CastleId,
            MapId = MapId,
            PosX = CastlePosX,
            PosY = CastlePosY,
            TemplateId = CastleTemplateId,
            Type = 1,
            OccupyPlayerId = PlayerId,
            OccupyPlayerName = NickName,
            OccupyLeagueName = "",
            State = 0,
            DefenceLefttime = 0,
            CastleName = CastleName,
            LeftEnergy = LeftEnergy,
            Grade = Grades,
            isdefenceBuffer = false,
            vipcastleView = 0,
            VipType = 1,
        });

        _ = client.SendAsync(Opcode.BuildingInfoListMsg, new BuildingInfoListMsg { Result = true });

        _ = client.SendAsync(Opcode.BuildOrderList, new BuildOrderList());

        _ = client.SendAsync(Opcode.FriendRelationList, new FriendRelationList { MaxPage = 1, CurPage = 1 });

        _ = client.SendAsync(Opcode.LoadFarmRsp, new LoadFarmRsp());

        _ = client.SendAsync(Opcode.LoginStateMsg, new LoginStateMsg { PlayerId = PlayerId, State = 1 });
    }
}
