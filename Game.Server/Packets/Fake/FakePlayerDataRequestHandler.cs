using com.road.yishi.proto.army;
using com.road.yishi.proto.building;
using com.road.yishi.proto.farm;
using com.road.yishi.proto.player;
using com.road.yishi.proto.simple;
using Game.Network.Clients;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Fake;

[FakePacket(Opcode.LoginLoadReq)]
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
    private const int LeftEnergy = 500;

    private static readonly (int Id, int TemplateId, int Property1, int Property2)[] StarterBuildings =
    [
        (5271, 40201, 0, 0),
        (5270, 120101, 900, 0),
        (5269, 90103, 0, 5),
    ];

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

        _ = client.SendAsync(Opcode.SendSysProperty, new SystemPropertyMsg
        {
            SysCurtime = now,
            sysstarTime = now,
        });

        _ = client.SendAsync(Opcode.SendVersion, new VersionMsg
        {
            OpenVersion = false,
            VersionId = 0,
            OpenStory = false,
            Module = 0,
        });

        _ = client.SendAsync(Opcode.PlayerAasRefresh, new PlayerAASRefreshMsg
        {
            aasOnlineTime = 0,
            isCloseAAS = true,
            sysSwitch = false,
        });

        _ = client.SendAsync(Opcode.ChallengeTime, new ChallengeCoolTimeMsg
        {
            LeftTime = 0,
            ChallengeCount = 0,
            TotalCount = 5,
            Type = 2,
            totalbuyCount = 0,
        });

        _ = client.SendAsync(Opcode.SnsReq, new SNSInfoMsg
        {
            Id = PlayerId,
            UserId = PlayerId,
            Nickname = NickName,
            SignDesc = "",
            Sex = Sex,
            HeadId = Pic,
        });

        _ = client.SendAsync(Opcode.LoadCastle, new BaseCastleMsg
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

        var buildings = new BuildingInfoListMsg { Result = true };
        buildings.Buildings.AddRange(StarterBuildings.Select(building => new BuildingInfoMsg
        {
            UserId = PlayerId,
            BuildingId = building.Id,
            CastleId = 0,
            CreatedDate = "",
            IsExist = false,
            TemplateId = building.TemplateId,
            SonType = building.TemplateId / 100,
            Propterty1 = building.Property1,
            Propterty2 = building.Property2,
        }));

        _ = client.SendAsync(Opcode.LoadBuild, buildings);

        var buildOrders = new BuildOrderList();
        buildOrders.BuildOrders.Add(new OrderInfoMsg
        {
            OrderId = 1,
            OrderType = 1,
            RemainTime = 0,
            UserId = PlayerId,
            BeginTime = now,
            NeedTime = 0,
        });

        _ = client.SendAsync(Opcode.LoadBuildOrder, buildOrders);

        _ = client.SendAsync(Opcode.LoadFriendList, new FriendRelationList { MaxPage = 1, CurPage = 1 });

        _ = client.SendAsync(Opcode.LoadWater, new LoadFarmRsp());

        _ = client.SendAsync(Opcode.PlayerLoginState, new LoginStateMsg { PlayerId = PlayerId, State = 1 });
    }
}
