using com.road.yishi.proto.building;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.BuildingUpgrade)]
public sealed class BuildingUpgradeHandler(
    TemplateCatalog templates,
    GameRules rules,
    BuildingCreator creator,
    TimeProvider clock,
    ILogger<BuildingUpgradeHandler> logger) : PacketHandler<BuildingOptionReqMsg>
{
    public override async ValueTask HandleAsync(GameClient client, PacketHeader header, BuildingOptionReqMsg message)
    {
        if (client.Player is not { } player)
        {
            return;
        }

        if (player.Buildings.Find(message.BuildingId) is not { } building)
        {
            Refuse(player, message, "the building does not belong to the player");
            return;
        }

        if (templates.Find<BuildingTempInfo>(building.TemplateId) is not { NextGradeTemplateId: not 0 } current
            || templates.Find<BuildingTempInfo>(current.NextGradeTemplateId) is not { } next)
        {
            Refuse(player, message, "the building is at its maximum level");
            return;
        }

        if (next.PlayerGrades > player.Profile.Grades)
        {
            Refuse(player, message, $"it needs player level {next.PlayerGrades}");
            return;
        }

        if (!PrerequisitesMet(player.Buildings, next))
        {
            Refuse(player, message, $"it needs the buildings {next.PreTemplateId}");
            return;
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var orderType = (BuildingMasterType)next.MasterType is BuildingMasterType.InternalTechnology or BuildingMasterType.MilitaryTechnology
            ? BuildOrderType.Technology
            : BuildOrderType.Building;

        if (player.BuildQueue.FindIdle(orderType, now) is not { } order)
        {
            Refuse(player, message, $"no idle queue of type {orderType}");
            return;
        }

        var castle = player.Castle;

        castle.UpdateGold(templates, rules.Gold, player.Buildings, now);

        if (castle.Gold < next.GoldConsume || castle.Crystals < next.CrystalsConsume)
        {
            Refuse(player, message, "not enough gold or crystals");
            return;
        }

        var unlocked = await creator.CreateUnlockedByAsync(player, next, client.ConnectionAborted);

        castle.TrySpend(next.GoldConsume, next.CrystalsConsume);

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(castle));

        var upgraded = building with { TemplateId = next.TemplateId };
        var started = order with { BeginTime = now, NeedTime = next.UpgradeTime };

        player.Buildings.Replace(upgraded);
        player.BuildQueue.Replace(started);
        castle.UpdateGold(templates, rules.Gold, player.Buildings, now);

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(castle));
        _ = player.SendAsync(Opcode.BuildingOrderInfo, BuildQueuePackets.Started(started));
        _ = player.SendAsync(Opcode.BuildingInfoList, BuildingPackets.Changed(player, [upgraded, .. unlocked]));
    }

    private bool PrerequisitesMet(PlayerBuildings buildings, BuildingTempInfo next)
    {
        foreach (var part in next.PreTemplateId.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!int.TryParse(part, out var templateId) || templateId == 0)
            {
                continue;
            }

            if (templates.Find<BuildingTempInfo>(templateId) is not { } required
                || !buildings.Has(required.SonType, required.BuildingGrade))
            {
                return false;
            }
        }

        return true;
    }

    private void Refuse(GamePlayer player, BuildingOptionReqMsg message, string reason) =>
        logger.LogWarning("Player {PlayerId} could not upgrade building {BuildingId}: {Reason}", player.PlayerId, message.BuildingId, reason);
}
