using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.RefiningSoulSwap)]
public sealed class RefiningSoulSwapHandler(
    TemplateCatalog templates,
    GameRules rules,
    TimeProvider clock,
    RefiningSoulPackets packets,
    LoginPackets loginPackets,
    DailyGuide dailyGuide,
    ILogger<RefiningSoulSwapHandler> logger) : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        var refining = rules.SoulRefining;
        var localNow = clock.GetLocalNow().DateTime;
        var profile = player.Profile;
        var done = profile.RefiningsToday(localNow, refining.ResetHour.Value);
        var cost = Math.Min((done + 1) * refining.DiamondsPerUse.Value, refining.MaxDiamonds.Value);

        if (profile.Grades < packets.MinPlayerLevel
            || done >= packets.DailyCount
            || !profile.SpendDiamonds(cost, boundFirst: false))
        {
            logger.LogWarning("Player {PlayerId} cannot summon ({Done} done today, {Cost} diamonds)", player.PlayerId, done, cost);
            return ValueTask.CompletedTask;
        }

        var soul = Grade(player, BuildingType.Barracks) * packets.BarracksMultiplier
            + Grade(player, BuildingType.Residence) * packets.ResidenceMultiplier;

        profile.RefineSoul(localNow, refining.ResetHour.Value, soul);

        _ = player.SendAsync(Opcode.RefiningSoulRefreshed, packets.Refreshed(player, soul));
        _ = player.SendAsync(Opcode.PlayerInfo, loginPackets.PlayerInfo(player));

        if (dailyGuide.Count(player, LeedType.SpendDiamonds) is { } raised)
        {
            _ = player.SendAsync(Opcode.ChatChannel, raised);
        }

        logger.LogInformation("Player {PlayerId} summoned {Soul} spirits for {Cost} diamonds ({Count} today)", player.PlayerId, soul, cost, done + 1);

        return ValueTask.CompletedTask;
    }

    private int Grade(GamePlayer player, BuildingType type) =>
        player.Buildings.All.FirstOrDefault(building => building.SonType == (int)type) is { } building
            ? templates.Get<BuildingTempInfo>(building.TemplateId).BuildingGrade
            : 0;
}
