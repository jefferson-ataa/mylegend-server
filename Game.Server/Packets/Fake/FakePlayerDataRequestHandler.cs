using System.Collections.Concurrent;
using com.road.yishi.proto.army;
using com.road.yishi.proto.building;
using com.road.yishi.proto.farm;
using com.road.yishi.proto.player;
using com.road.yishi.proto.simple;
using Game.Network.Clients;
using Game.Network.Protocol;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Serilog;

namespace Game.Server.Packets.Fake;

// Responds to the real "loginDataReq" (code 8224) with the 10 fabricated init packets, mirroring
// TcpServer.ps1's Send-LoginInitData, followed by LoginStateMsg (code 6). Only active when
// FakeModeSettings.Enabled - see PacketHandlerRegistry's fake-override pass.
[FakePacket(Opcode.PlayerDataMsg)]
public sealed class FakePlayerDataRequestHandler : PacketHandler<PlayerDataMsg>
{
    // Mirrors TcpServer.ps1's default parameters (-PlayerId, -NickName, -Sex, -Pic, -Grades,
    // -CastleId, -MapId, -CastlePosX, -CastlePosY, -CastleTemplateId, -CastleName, -LeftEnergy).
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

    // The handler instance is shared across every connection (built once by
    // PacketHandlerRegistry), so per-client "already sent" state has to be keyed by client, not
    // held as instance state. Same guard as TcpServer.ps1's $State.InitDataSent.
    private readonly ConcurrentDictionary<Guid, bool> _initDataSent = new();

    public override void Handle(GameClient client, in PacketHeader header, PlayerDataMsg message)
    {
        if (!_initDataSent.TryAdd(client.Id, true))
        {
            Log.Warning(
                "[FAKE MODE] Ignoring repeated loginDataReq from client {ClientId} - init data already sent",
                client.Id);

            return;
        }

        SendInitData(client);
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
            // Must not be 1, or the client returns early without doing anything with the packet.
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

        Log.Warning("[FAKE MODE] Sent 10 fabricated init packets to client {ClientId}", client.Id);

        // Must come after the 10 init packets, never right after PlayerMsg: SceneManager isn't
        // initialized yet at that point and setScene() would fail silently
        // (Docs/04-handshake-login.md).
        _ = client.SendAsync(Opcode.LoginStateMsg, new LoginStateMsg { PlayerId = PlayerId, State = 1 });
    }
}
