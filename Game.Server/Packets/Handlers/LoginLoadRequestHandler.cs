using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LoginLoadReq)]
public sealed class LoginLoadRequestHandler(LoginPackets packets, ILogger<LoginLoadRequestHandler> logger) : PacketHandler<PlayerDataMsg>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, PlayerDataMsg message)
    {
        if (client.Player is not { } player)
        {
            logger.LogWarning("Ignoring loginDataReq from client {ClientId} before login", client.Id);
            return ValueTask.CompletedTask;
        }

        if (!player.LoginDataSent && message.Castle)
        {
            player.LoginDataSent = true;
            packets.SendInitData(player);
            return ValueTask.CompletedTask;
        }

        if (player.LoginDataSent && !player.LoginStateSent && message.Quest)
        {
            player.LoginStateSent = true;
            packets.SendLoginState(player);
            return ValueTask.CompletedTask;
        }

        logger.LogDebug("No login data to send for player {PlayerId} on this loginDataReq", player.PlayerId);

        return ValueTask.CompletedTask;
    }
}
