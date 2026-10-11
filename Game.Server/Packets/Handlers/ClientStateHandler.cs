using com.road.yishi.proto.player;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.PlayerClientState)]
public sealed class ClientStateHandler(ILogger<ClientStateHandler> logger) : PlayerPacketHandler<LoginStateMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, LoginStateMsg message)
    {
        if (!Enum.IsDefined((ClientState)message.State))
        {
            logger.LogWarning("Player {PlayerId} reported an unknown client state {State}", player.PlayerId, message.State);
            return ValueTask.CompletedTask;
        }

        player.Profile.SetLoginState(message.State);

        return ValueTask.CompletedTask;
    }
}
