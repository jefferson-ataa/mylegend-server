using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Players.Authentication;
using Game.Server.Players.Login;
using Game.Server.World;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LoginGateway)]
public sealed class LoginRequestHandler(
    LoginAuthenticator authenticator,
    WorldManager world,
    LoginPackets packets,
    ILogger<LoginRequestHandler> logger) : PacketHandler<LoginReqMsg>
{
    public override async ValueTask HandleAsync(GameClient client, PacketHeader header, LoginReqMsg message)
    {
        if (!LoginKeyExchangeHandler.TryApply(client, message))
        {
            logger.LogWarning(
                "Dropping client {ClientId}: LoginReqMsg carries invalid ekeys [{Ekeys}]",
                client.Id,
                string.Join(',', message.Ekeys ?? []));

            client.Disconnect();
            return;
        }

        var playerId = header.ClientId;

        if (!await authenticator.AuthenticateAsync(playerId, message.Key, client.ConnectionAborted))
        {
            logger.LogWarning("Dropping client {ClientId}: player {PlayerId} failed authentication", client.Id, playerId);

            client.Disconnect();
            return;
        }

        if (await world.LoginAsync(playerId, client, client.ConnectionAborted) is not { } player)
        {
            logger.LogWarning("Dropping client {ClientId}: player {PlayerId} could not be loaded", client.Id, playerId);

            client.Disconnect();
            return;
        }

        client.Player = player;

        _ = player.SendAsync(Opcode.PlayerInfo, packets.PlayerInfo(player));

        logger.LogInformation(
            "Player {PlayerId} '{NickName}' logged in from client {ClientId}",
            playerId,
            player.Profile.NickName,
            client.Id);
    }
}
