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

[Packet(Opcode.LuckySwap)]
public sealed class LuckySwapHandler(
    TemplateCatalog templates,
    GameRules rules,
    TimeProvider clock,
    AlchemyPackets packets,
    LoginPackets loginPackets,
    DailyGuide dailyGuide,
    ILogger<LuckySwapHandler> logger) : PlayerPacketHandler<EmptyMessage>
{
    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, EmptyMessage message)
    {
        var alchemy = rules.Alchemy;
        var localNow = clock.GetLocalNow().DateTime;
        var profile = player.Profile;
        var done = profile.AlchemiesToday(localNow, alchemy.ResetHour.Value);
        var cost = Math.Min((done + 1) * alchemy.DiamondsPerUse.Value, alchemy.MaxDiamonds.Value);

        if (profile.Grades < alchemy.MinPlayerLevel.Value
            || done >= alchemy.DailyCount.Value
            || !profile.SpendDiamonds(cost, boundFirst: false))
        {
            logger.LogWarning("Player {PlayerId} cannot do an alchemy ({Done} done today, {Cost} diamonds)", player.PlayerId, done, cost);
            return ValueTask.CompletedTask;
        }

        var gold = Property1(player, BuildingType.TownHall) * alchemy.TownHallMultiplier.Value
            + Property1(player, BuildingType.Refinery) * alchemy.RefineryMultiplier.Value;
        var castle = player.Castle;

        castle.UpdateGold(templates, rules.Gold, player.Buildings, clock.GetUtcNow().UtcDateTime);
        castle.Earn(gold, 0, alchemy.GoldCappedByMax.Value);
        profile.Transmute(localNow, alchemy.ResetHour.Value);

        _ = player.SendAsync(Opcode.LuckyRefreshed, packets.Refreshed(player, gold));
        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));
        _ = player.SendAsync(Opcode.PlayerInfo, loginPackets.PlayerInfo(player));

        if (dailyGuide.Count(player, LeedType.SpendDiamonds) is { } raised)
        {
            _ = player.SendAsync(Opcode.ChatChannel, raised);
        }

        logger.LogInformation("Player {PlayerId} did alchemy {Count} for {Cost} diamonds and {Gold} gold", player.PlayerId, done + 1, cost, gold);

        return ValueTask.CompletedTask;
    }

    private int Property1(GamePlayer player, BuildingType type) =>
        player.Buildings.All.FirstOrDefault(building => building.SonType == (int)type) is { } building
            ? templates.Get<BuildingTempInfo>(building.TemplateId).Property1
            : 0;
}
