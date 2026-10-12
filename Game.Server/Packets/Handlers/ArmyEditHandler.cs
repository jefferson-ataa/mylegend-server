using com.road.yishi.proto.army;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.ArmyEdit)]
public sealed class ArmyEditHandler(
    TemplateCatalog templates,
    ArmyPackets armyPackets,
    ILogger<ArmyEditHandler> logger) : PlayerPacketHandler<ArmyPawnInfoMsg>
{
    private const int ArmySlot = 0;

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, ArmyPawnInfoMsg message)
    {
        var count = message.OwnPawns;
        var template = templates.Find<PawnTempInfo>(message.TempateId);
        var stock = template is null ? null : player.Pawns.Find(template.SonType);
        var leadership = armyPackets.Hero(player).TotalConatArmy;

        if (message.Sites != ArmySlot
            || template is null
            || count < 0
            || count > 0 && (stock is null || stock.TemplateId != template.TemplateId || count > stock.OwnPawns + stock.InArmy)
            || (long)count * template.NeedPopulation > leadership)
        {
            logger.LogWarning(
                "Player {PlayerId} cannot put {Count} of troop {TemplateId} in slot {Sites} of the army (leadership {Leadership})",
                player.PlayerId,
                count,
                message.TempateId,
                message.Sites,
                leadership);

            return ValueTask.CompletedTask;
        }

        var changed = player.Pawns.PutInArmy(template.SonType, count);
        var edited = new ArmyEditRspMsg();
        edited.ArmyPawns.AddRange(armyPackets.ArmyPawns(player));

        var castle = new ArmyPawnUpdatedMsg();
        castle.ArmyPawns.AddRange(changed.Select(pawn => armyPackets.CastlePawn(player, templates.Get<PawnTempInfo>(pawn.TemplateId), pawn.OwnPawns)));

        _ = player.SendAsync(Opcode.ArmySerial, armyPackets.Serial(player));
        _ = player.SendAsync(Opcode.ArmyEdited, edited);
        _ = player.SendAsync(Opcode.ArmyPawnUpdated, castle);

        logger.LogInformation("Player {PlayerId} put {Count} of troop {TemplateId} in the army", player.PlayerId, count, template.TemplateId);

        return ValueTask.CompletedTask;
    }
}
