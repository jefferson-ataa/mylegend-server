using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Players.BuildQueue;
using Game.Server.Players.Castle;
using Microsoft.Extensions.Logging;

namespace Game.Server.Players.Buildings;

public sealed class BuildingUpgrader(
    TemplateCatalog templates,
    CastleEconomy economy,
    TimeProvider clock,
    ILogger<BuildingUpgrader> logger)
{
    public Result Upgrade(GamePlayer player, int buildingId)
    {
        if (player.Buildings.Find(buildingId) is not { } building)
        {
            return Result.Failed(FailureReason.UnknownBuilding);
        }

        if (templates.Find<BuildingTempInfo>(building.TemplateId) is not { NextGradeTemplateId: not 0 } current
            || templates.Find<BuildingTempInfo>(current.NextGradeTemplateId) is not { } next)
        {
            return Result.Failed(FailureReason.MaxLevel);
        }

        if (next.PlayerGrades > player.Profile.Grades)
        {
            return Result.Failed(FailureReason.PlayerLevelTooLow);
        }

        if (!PrerequisitesMet(player.Buildings, next))
        {
            return Result.Failed(FailureReason.MissingPrerequisite);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var orderType = next.MasterType is BuildingType.InternalTechnology or BuildingType.MilitaryTechnology
            ? PlayerBuildQueue.Order.Technology
            : PlayerBuildQueue.Order.Building;

        if (player.BuildQueue.FindIdle(orderType, now) is not { } order)
        {
            return Result.Failed(FailureReason.QueueBusy);
        }

        var before = economy.Accrue(player);

        if (!player.Castle.TrySpend(next.GoldConsume, next.CrystalsConsume))
        {
            return Result.Failed(FailureReason.NotEnoughResources);
        }

        var upgraded = building with { TemplateId = next.TemplateId };
        var started = order with { BeginTime = now, NeedTime = next.UpgradeTime };

        player.Buildings.Replace(upgraded);
        player.BuildQueue.Replace(started);

        WarnAboutUnlock(player, next);

        return new Result(null, upgraded, started, before);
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

    public enum FailureReason
    {
        UnknownBuilding,
        MaxLevel,
        PlayerLevelTooLow,
        MissingPrerequisite,
        QueueBusy,
        NotEnoughResources,
    }

    public sealed record Result(
        FailureReason? Failure,
        PlayerBuildings.Building? Building = null,
        PlayerBuildQueue.Order? Order = null,
        CastleEconomy.Production? ProductionBeforeUpgrade = null)
    {
        public bool Succeeded => Failure is null;

        public static Result Failed(FailureReason reason) => new(reason);
    }
}
