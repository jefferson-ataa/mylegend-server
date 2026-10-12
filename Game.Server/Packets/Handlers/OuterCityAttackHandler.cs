using System.Globalization;
using com.road.yishi.proto.army;
using com.road.yishi.proto.worldmap;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.OuterCityAttack)]
public sealed class OuterCityAttackHandler(
    OuterCityLands lands,
    ArmyPackets armyPackets,
    BattlePackets battlePackets,
    TimeProvider clock,
    ILogger<OuterCityAttackHandler> logger) : PlayerPacketHandler<MapPhysicAttackMsg>
{
    private const int FightingLand = 4;

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, MapPhysicAttackMsg message)
    {
        var land = lands.All.FirstOrDefault(land => land.PosX == message.PosX && land.PosY == message.PosY);
        var setup = land is null ? null : lands.BattleOf(land);

        if (message.MapId != player.Castle.MapId || land is null || setup is null || player.Battle.Current is not null)
        {
            logger.LogWarning(
                "Player {PlayerId} cannot attack ({PosX}, {PosY}) of map {MapId}",
                player.PlayerId,
                message.PosX,
                message.PosY,
                message.MapId);

            return ValueTask.CompletedTask;
        }

        var fight = player.Battle.Start(setup.MapTempId, 0, setup, [], land.Id);
        var updatedLand = OuterCityPhysicsHandler.WildLand(land, clock.GetLocalNow().DateTime.ToString(OuterCityPhysicsHandler.CreateDateFormat, CultureInfo.InvariantCulture));
        updatedLand.State = FightingLand;
        updatedLand.CurArmyIds = [player.PlayerId];

        _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Fighting));
        _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Fighting));
        _ = player.SendAsync(Opcode.MapUpdated, new MapUpdatedMsg { UpdatedType = (int)MapUpdateType.WildLand, WildLand = updatedLand });
        _ = player.SendAsync(Opcode.BattlePrepare, battlePackets.Prepare(player, fight));

        logger.LogInformation("Player {PlayerId} attacked land {LandId} at ({PosX}, {PosY})", player.PlayerId, land.Id, land.PosX, land.PosY);

        return ValueTask.CompletedTask;
    }
}
