using System.Globalization;
using com.road.yishi.proto.army;
using com.road.yishi.proto.chat;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.ArmyRecruit)]
public sealed class ArmyRecruitHandler(
    TemplateCatalog templates,
    GameRules rules,
    TimeProvider clock,
    QuestPackets questPackets,
    ILogger<ArmyRecruitHandler> logger) : PlayerPacketHandler<ArmyPawnInfoMsg>
{
    private const int NoticeChannel = 7;

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, ArmyPawnInfoMsg message)
    {
        var count = message.OwnPawns;
        var castle = player.Castle;
        var pawns = player.Pawns;

        castle.UpdateGold(templates, rules.Gold, player.Buildings, clock.GetUtcNow().UtcDateTime);

        if (templates.Find<PawnTempInfo>(message.TempateId) is not { } pawn
            || count <= 0
            || !player.Buildings.Has(pawn.NeedBuilding / 100, pawn.NeedBuilding % 100)
            || pawns.Find(pawn.SonType) is { } stock && stock.TemplateId != pawn.TemplateId
            || pawns.Population + (long)count * pawn.NeedPopulation > castle.MaxPopulation)
        {
            logger.LogWarning(
                "Player {PlayerId} cannot recruit {Count} of troop {TemplateId} (population {Population}/{MaxPopulation})",
                player.PlayerId,
                count,
                message.TempateId,
                pawns.Population,
                castle.MaxPopulation);

            return ValueTask.CompletedTask;
        }

        var cost = rules.Army.RecruitCostsGold.Value ? Cost(player, pawn, count) : 0;

        if (!castle.TrySpend(cost, 0))
        {
            logger.LogWarning("Player {PlayerId} has no {Cost} gold to recruit {Count} of troop {TemplateId}", player.PlayerId, cost, count, pawn.TemplateId);

            return ValueTask.CompletedTask;
        }

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));

        var counted = CountRecruits(player, pawn, count);

        if (counted.Count > 0)
        {
            _ = player.SendAsync(Opcode.QuestUpdated, questPackets.Updated(player, counted));
        }

        var recruited = pawns.Recruit(pawn.SonType, pawn.TemplateId, count, pawn.NeedPopulation);
        var updated = new ArmyPawnUpdatedMsg();
        updated.ArmyPawns.Add(ArmyPackets.CastlePawn(pawn, recruited.OwnPawns));

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));
        _ = player.SendAsync(Opcode.ArmyPawnUpdated, updated);
        _ = player.SendAsync(Opcode.ChatNotice, new ChatChannelMsg
        {
            Channel = NoticeChannel,
            EncodeMsg = string.Format(CultureInfo.InvariantCulture, rules.Army.RecruitedMessage.Value, count, pawn.PawnName),
        });

        logger.LogInformation(
            "Player {PlayerId} recruited {Count} of troop {TemplateId} for {Cost} gold, now {OwnPawns}",
            player.PlayerId,
            count,
            pawn.TemplateId,
            cost,
            recruited.OwnPawns);

        return ValueTask.CompletedTask;
    }

    private List<PlayerQuests.Quest> CountRecruits(GamePlayer player, PawnTempInfo pawn, int count)
    {
        var counted = new List<PlayerQuests.Quest>();
        var masterType = pawn.MasterType.ToString(CultureInfo.InvariantCulture);

        foreach (var quest in player.Quests.All.ToList())
        {
            var conditions = templates.All<QuestConditionInfo>()
                .Where(condition => condition.TemplateId == quest.QuestId)
                .OrderBy(condition => condition.RowNumber)
                .Take(4)
                .ToList();
            var updated = quest;

            for (var index = 0; index < conditions.Count; index++)
            {
                if (conditions[index].CondictionType == (int)QuestConditionType.RecruitPawn && conditions[index].Para1 == masterType)
                {
                    updated = player.Quests.AddToCondition(quest.QuestId, index, count);
                }
            }

            if (updated != quest)
            {
                counted.Add(updated);
            }
        }

        return counted;
    }

    private int Cost(GamePlayer player, PawnTempInfo pawn, int count)
    {
        var discount = player.Buildings.All
            .Where(building => building.SonType == pawn.NeedBuilding / 100)
            .Select(building => templates.Get<BuildingTempInfo>(building.TemplateId).Property4)
            .DefaultIfEmpty(0)
            .Max();

        return (int)Math.Ceiling(count * pawn.GoldConsume * (1 - discount / 100.0));
    }
}
