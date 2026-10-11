using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.PlayerClientState)]
public sealed class ClientStateHandler(ILogger<ClientStateHandler> logger) : PacketHandler<LoginStateMsg>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, LoginStateMsg message)
    {
        if (client.Player is not { } player)
        {
            return ValueTask.CompletedTask;
        }

        if (!Enum.IsDefined((ClientState)message.State))
        {
            logger.LogWarning("Player {PlayerId} reported an unknown client state {State}", player.PlayerId, message.State);
            return ValueTask.CompletedTask;
        }

        player.Profile.SetLoginState(message.State);

        return ValueTask.CompletedTask;
    }
}
