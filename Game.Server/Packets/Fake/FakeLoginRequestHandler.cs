using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Game.Server.World;
using Serilog;

namespace Game.Server.Packets.Fake;

// Responds to the real LoginReqMsg (code 20001) with a fabricated PlayerMsg, mirroring
// TcpServer.ps1's Send-PlayerMsg. Only active when FakeModeSettings.Enabled - see
// PacketHandlerRegistry's fake-override pass.
[FakePacket(Opcode.LoginReqMsg)]
public sealed class FakeLoginRequestHandler : PacketHandler<LoginReqMsg>
{
    // Mirrors TcpServer.ps1's default parameters (-PlayerId, -NickName, -Sex, -Pic, -Camp,
    // -Grades, -NoviceProcess). Fixed on purpose - no .env plumbing for this, see the plan.
    private const int PlayerId = 1001;
    private const string NickName = "Jogador";
    private const int Sex = 1;
    private const int Pic = 1;
    private const int Camp = 1;
    private const int Grades = 80;
    private const int NoviceProcess = 35200;

    public override void Handle(GameClient client, in PacketHeader header, LoginReqMsg message)
    {
        if (message.Ekeys is { Length: 8 } ekeys)
        {
            client.SetEncryptionKeys(Array.ConvertAll(ekeys, value => (byte)value));
        }

        // Fabricated PlayerId rather than header.ClientId, to match the PlayerMsg sent just below.
        client.Player = new GamePlayer(client)
        {
            PlayerId = PlayerId,
            NickName = NickName,
            LoginKey = message.Key,
        };

        var playerMsg = new PlayerMsg
        {
            PlayerId = PlayerId,
            NickName = NickName,
            Sex = Sex,
            Pic = Pic,
            Camp = Camp,
            State = 0,
            // Field 11 must exist even when empty, never be missing: TaskManage.as:84 reads
            // questSite.length without a null check (Docs/04-handshake-login.md).
            QuestSiteLen = 0,
            QuestSite = [],
            Grades = Grades,
            NoviceProcess = NoviceProcess,
        };

        _ = client.SendAsync(Opcode.PlayerMsg, playerMsg, clientId: PlayerId);

        Log.Warning(
            "[FAKE MODE] Sent fabricated PlayerMsg to client {ClientId} in response to LoginReqMsg",
            client.Id);
    }
}
