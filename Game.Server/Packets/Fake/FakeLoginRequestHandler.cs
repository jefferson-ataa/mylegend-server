using Game.Server.Network;
using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Players;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Fake;

[FakePacket(Opcode.LoginGateway)]
public sealed class FakeLoginRequestHandler(ILogger<FakeLoginRequestHandler> logger) : PacketHandler<LoginReqMsg>
{
    private const int PlayerId = 1001;
    private const string NickName = "Jogador";
    private const int Sex = 1;
    private const int Pic = 1;
    private const int Camp = 1;
    private const int Grades = 80;
    private const int NoviceProcess = 35200;

    public override ValueTask HandleAsync(GameClient client, PacketHeader header, LoginReqMsg message)
    {
        if (!LoginKeyExchangeHandler.TryApply(client, message))
        {
            logger.LogWarning("[FAKE MODE] Dropping client {ClientId}: LoginReqMsg carries invalid ekeys", client.Id);
            client.Disconnect();

            return ValueTask.CompletedTask;
        }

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
            QuestSiteLen = 0,
            QuestSite = [],
            Grades = Grades,
            NoviceProcess = NoviceProcess,
        };

        _ = client.SendAsync(Opcode.PlayerInfo, playerMsg, clientId: PlayerId);

        logger.LogWarning(
            "[FAKE MODE] Sent fabricated PlayerMsg to client {ClientId} in response to LoginReqMsg",
            client.Id);

        return ValueTask.CompletedTask;
    }
}
