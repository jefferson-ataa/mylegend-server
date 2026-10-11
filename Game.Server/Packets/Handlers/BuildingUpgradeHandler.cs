using com.road.yishi.proto.building;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.BuildingUpgrade)]
public sealed class BuildingUpgradeHandler(
    TemplateCatalog templates,
    TimeProvider clock,
    ILogger<BuildingUpgradeHandler> logger) : PacketHandler<BuildingOptionReqMsg>
{
    public override ValueTask HandleAsync(GameClient client, PacketHeader header, BuildingOptionReqMsg message)
    {
        if (client.Player is not { } player)
        {
            return ValueTask.CompletedTask;
        }

        if (player.Buildings.Find(message.BuildingId) is not { } building)
        {
            return Refuse(player, message, "the building does not belong to the player");
        }

        if (templates.Find<BuildingTempInfo>(building.TemplateId) is not { NextGradeTemplateId: not 0 } current
            || templates.Find<BuildingTempInfo>(current.NextGradeTemplateId) is not { } next)
        {
            return Refuse(player, message, "the building is at its maximum level");
        }

        if (next.PlayerGrades > player.Profile.Grades)
        {
            return Refuse(player, message, $"it needs player level {next.PlayerGrades}");
        }

        if (!PrerequisitesMet(player.Buildings, next))
        {
            return Refuse(player, message, $"it needs the buildings {next.PreTemplateId}");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var orderType = (BuildingMasterType)next.MasterType is BuildingMasterType.InternalTechnology or BuildingMasterType.MilitaryTechnology
            ? BuildOrderType.Technology
            : BuildOrderType.Building;

        if (player.BuildQueue.FindIdle(orderType, now) is not { } order)
        {
            return Refuse(player, message, $"no idle queue of type {orderType}");
        }

        var castle = player.Castle;

        castle.UpdateGold(templates, player.Buildings, now);

        if (!castle.TrySpend(next.GoldConsume, next.CrystalsConsume))
        {
            return Refuse(player, message, "not enough gold or crystals");
        }

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(castle));

        var upgraded = building with { TemplateId = next.TemplateId };
        var started = order with { BeginTime = now, NeedTime = next.UpgradeTime };

        player.Buildings.Replace(upgraded);
        player.BuildQueue.Replace(started);
        castle.UpdateGold(templates, player.Buildings, now);

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(castle));
        _ = player.SendAsync(Opcode.BuildingOrderInfo, BuildQueuePackets.Started(started));
        _ = player.SendAsync(Opcode.BuildingInfoList, BuildingPackets.Changed(player, upgraded));

        WarnAboutUnlock(player, next);

        return ValueTask.CompletedTask;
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

    private void WarnAboutUnlock(GamePlayer player, BuildingTempInfo next)
    {
        if (next.NextTemplateId == 0
            || templates.Find<BuildingTempInfo>(next.NextTemplateId) is not { } unlocked
            || player.Buildings.Has(unlocked.SonType, 0))
        {
            return;
        }

        logger.LogWarning(
            "Player {PlayerId} reached {TemplateId}, which unlocks {UnlockedTemplateId}, but creating buildings is not implemented",
            player.PlayerId,
            next.TemplateId,
            unlocked.TemplateId);
    }

    private ValueTask Refuse(GamePlayer player, BuildingOptionReqMsg message, string reason)
    {
        logger.LogWarning("Player {PlayerId} could not upgrade building {BuildingId}: {Reason}", player.PlayerId, message.BuildingId, reason);

        return ValueTask.CompletedTask;
    }
}
