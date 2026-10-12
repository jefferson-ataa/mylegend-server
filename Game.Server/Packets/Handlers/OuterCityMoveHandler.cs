using com.road.yishi.proto.worldmap;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.OuterCityMove)]
public sealed class OuterCityMoveHandler(ILogger<OuterCityMoveHandler> logger) : PlayerPacketHandler<PosMoveMsg>
{
    private const int PixelsPerTile = 20;

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, PosMoveMsg message)
    {
        if (message.MapId != player.Castle.MapId || message.ArmyId != player.PlayerId || message.Routes.Count == 0)
        {
            logger.LogDebug(
                "Player {PlayerId} moved army {ArmyId} on outer city map {MapId}, not their own {OwnMapId}",
                player.PlayerId,
                message.ArmyId,
                message.MapId,
                player.Castle.MapId);

            return ValueTask.CompletedTask;
        }

        var last = message.Routes[^1];
        player.OuterCityArmy.MoveTo(last.X / PixelsPerTile, last.Y / PixelsPerTile);

        return ValueTask.CompletedTask;
    }
}
