using com.road.yishi.proto.building;
using Game.Database.Templates;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.LandGiveUp)]
public sealed class LandGiveUpHandler(
    OuterCityLands lands,
    TemplateCatalog templates,
    GameRules rules,
    ILogger<LandGiveUpHandler> logger) : PlayerPacketHandler<BuildingReqMsg>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, BuildingReqMsg message)
    {
        var land = lands.All.FirstOrDefault(land => OuterCityPackets.Position(land) == message.Position);

        if (land is null || !player.Lands.GiveUp(land.Id))
        {
            logger.LogWarning("Player {PlayerId} cannot give up the land at {Position}, which is not theirs", player.PlayerId, message.Position);

            return ValueTask.CompletedTask;
        }

        _ = player.SendAsync(Opcode.LandGivenUp, OuterCityPackets.GivenUp(land));
        _ = player.SendAsync(Opcode.CastleLands, OuterCityPackets.Lands(player, lands, templates, rules.OuterCity));

        logger.LogInformation("Player {PlayerId} gave up land {LandId} at {Position}", player.PlayerId, land.Id, message.Position);

        return ValueTask.CompletedTask;
    }
}
