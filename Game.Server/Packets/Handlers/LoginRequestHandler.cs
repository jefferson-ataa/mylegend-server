using Game.Server.Network;
using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Server.Packets.Dispatch;
using Game.Server.Players;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LoginGateway)]
public sealed class LoginRequestHandler(ILogger<LoginRequestHandler> logger) : PacketHandler<LoginReqMsg>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, LoginReqMsg message)
    {
        if (!LoginKeyExchangeHandler.TryApply(client, message))
        {
            logger.LogWarning(
                "Dropping client {ClientId}: LoginReqMsg carries invalid ekeys [{Ekeys}]",
                client.Id,
                string.Join(',', message.Ekeys ?? []));

            client.Disconnect();

            return ValueTask.CompletedTask;
        }

        logger.LogInformation(
            "LoginReqMsg from client {ClientId}: headerClientId={HeaderClientId} key={Key}",
            client.Id,
            header.ClientId,
            message.Key);

        client.Player = new GamePlayer(client)
        {
            PlayerId = header.ClientId,
            LoginKey = message.Key,
        };

        logger.LogWarning(
            "Real login is not implemented yet - player {PlayerId} gets no PlayerMsg, enable FAKE_MODE to log in",
            header.ClientId);

        return ValueTask.CompletedTask;
    }
}
