using com.road.yishi.proto.army;
using Game.Database.Users;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.OuterCityPhysics)]
public sealed class OuterCityPhysicsHandler(
    UserDbContext database,
    OuterCityLands lands,
    TimeProvider clock,
    ILogger<OuterCityPhysicsHandler> logger) : PlayerPacketHandler<PhysicUpdateReqMsg>
{
    protected override async ValueTask HandleAsync(GameClient client, GamePlayer player, PhysicUpdateReqMsg message)
    {
        var castle = player.Castle;

        if (message.MapId != castle.MapId)
        {
            logger.LogWarning("Player {PlayerId} asked for the outer city of map {MapId}, not their own {OwnMapId}", player.PlayerId, message.MapId, castle.MapId);
            return;
        }

        var screens = OuterCityScreens.Parse(message.ReqGrid);
        var update = new PhysicListUpdateMsg { ReqGrid = message.ReqGrid ?? "" };

        if (screens.Contains(OuterCityScreens.Of(castle.PosX, castle.PosY)))
        {
            update.BaseCastles.Add(CastlePackets.Base(castle, player.PlayerId, player.Profile.NickName, player.Profile.Grades));
        }

        var neighbours = await database.Castles
            .AsNoTracking()
            .Where(other => other.MapId == castle.MapId && other.PlayerId != player.PlayerId)
            .Select(other => new
            {
                other.Id,
                other.MapId,
                other.PosX,
                other.PosY,
                other.TemplateId,
                other.Type,
                other.State,
                other.LeftEnergy,
                other.VipType,
                other.Name,
                other.PlayerId,
                other.Player.NickName,
                other.Player.Grades,
            })
            .ToListAsync(client.ConnectionAborted);

        update.BaseCastles.AddRange(neighbours
            .Where(other => screens.Contains(OuterCityScreens.Of(other.PosX, other.PosY)))
            .Select(other => CastlePackets.Base(
                other.Id,
                other.MapId,
                other.PosX,
                other.PosY,
                other.TemplateId,
                other.Type,
                other.State,
                other.LeftEnergy,
                other.VipType,
                other.Name,
                other.PlayerId,
                other.NickName,
                other.Grades)));

        var createDate = OuterCityPackets.CreateDate(clock);

        update.WildLands.AddRange(lands.All
            .Where(land => screens.Contains(OuterCityScreens.Of(land.PosX, land.PosY)))
            .Select(land => OuterCityPackets.WildLand(land, createDate, player.Lands.Has(land.Id) ? player : null)));

        _ = player.SendAsync(Opcode.OuterCityPhysicList, update);
    }
}
