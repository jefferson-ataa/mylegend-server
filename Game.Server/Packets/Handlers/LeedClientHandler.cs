using com.road.yishi.proto.leed;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LeedClient)]
public sealed class LeedClientHandler(ILogger<LeedClientHandler> logger) : PlayerPacketHandler<ClientReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, ClientReqMsg message)
    {
        logger.LogDebug("Player {PlayerId} ticked the day guide {TemplateId}, which the server does not count yet", player.PlayerId, message.TemplateId);

        return ValueTask.CompletedTask;
    }
}
