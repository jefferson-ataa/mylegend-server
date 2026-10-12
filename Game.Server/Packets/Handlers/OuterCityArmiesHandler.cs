using com.road.yishi.proto.army;
using com.road.yishi.proto.outercity;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;
using ArmyUpdatedGridMsg = com.road.yishi.proto.army.ArmyUpdatedGridMsg;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.OuterCityArmies)]
public sealed class OuterCityArmiesHandler(ILogger<OuterCityArmiesHandler> logger) : PlayerPacketHandler<OutercityReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, OutercityReqMsg message)
    {
        var castle = player.Castle;

        if (message.MapId != castle.MapId)
        {
            logger.LogWarning("Player {PlayerId} asked for the armies of map {MapId}, not their own {OwnMapId}", player.PlayerId, message.MapId, castle.MapId);
            return ValueTask.CompletedTask;
        }

        if (!OuterCityScreens.Parse(message.Files).Contains(OuterCityScreens.Of(castle.PosX, castle.PosY)))
        {
            return ValueTask.CompletedTask;
        }

        var profile = player.Profile;
        var grid = new ArmyUpdatedGridMsg();

        grid.UpdatedArmies.Add(new ArmyMsg
        {
            ArmyId = player.PlayerId,
            PlayerId = player.PlayerId,
            NickName = profile.NickName,
            MapId = castle.MapId,
            CurPosX = castle.PosX,
            CurPosY = castle.PosY,
            State = 0,
            Type = 0,
            herotempId = profile.Pic,
            Grades = profile.Grades,
            Job = profile.Job,
            Arm = "",
            Cloth = "",
            ConsortiaName = "",
        });

        _ = player.SendAsync(Opcode.OuterCityArmyGrid, grid);

        return ValueTask.CompletedTask;
    }
}
