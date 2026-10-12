using System.Globalization;
using com.road.yishi.proto.army;
using com.road.yishi.proto.campaign;
using com.road.yishi.proto.chat;
using com.road.yishi.proto.item;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Game.Server.Logic;

public sealed class BattleRunner(
    BattlePackets battlePackets,
    ArmyPackets armyPackets,
    PlayerPackets playerPackets,
    CampaignScriptPackets scriptPackets,
    QuestPackets questPackets,
    OuterCityLands lands,
    CampaignNodes campaignNodes,
    TemplateCatalog templates,
    GameRules rules,
    IServiceScopeFactory scopes,
    ItemPackets itemPackets,
    BuildQueuePackets queuePackets,
    DailyGuide dailyGuide,
    Random random,
    TimeProvider clock,
    ILogger<BattleRunner> logger)
{
    private const int EnemySide = 2;
    private const int SystemChatChannel = 3;
    private const string SingleCampaignScene = "SINGLE_CAMPAIGN_MAP_SCENE";

    public void Start(GamePlayer player, PlayerBattle.Fight fight)
    {
        fight.Loaded = true;

        if (!fight.Paused)
        {
            Run(player, fight);
        }
    }

    public void Pause(GamePlayer player, PlayerBattle.Fight fight)
    {
        fight.Paused = true;
        fight.StopClock(clock.GetUtcNow());
        _ = player.SendAsync(Opcode.BattleStop, BattlePackets.Stopped());
    }

    public void Resume(GamePlayer player, PlayerBattle.Fight fight)
    {
        if (!fight.Paused)
        {
            return;
        }

        fight.Paused = false;

        if (!fight.Loaded)
        {
            return;
        }

        if (!fight.Started)
        {
            Run(player, fight);
            return;
        }

        _ = FinishLaterAsync(player, fight, FrameTime(fight.FramesLeft), fight.StartClock(clock.GetUtcNow()));
    }

    public void UseSkill(GamePlayer player, PlayerBattle.Fight fight, int livingId, int skillId)
    {
        var order = fight.TakeSkillOrder(livingId, skillId);

        _ = player.SendAsync(Opcode.BattleSkill, BattlePackets.SkillOrdered(fight, livingId, skillId, order));
    }

    private void Run(GamePlayer player, PlayerBattle.Fight fight)
    {
        _ = player.SendAsync(Opcode.BattleStart, BattlePackets.Start(fight));

        var startedAt = clock.GetLocalNow().DateTime;

        foreach (var order in fight.Setup.Orders ?? [])
        {
            _ = player.SendAsync(Opcode.BattleAttack, BattlePackets.Order(fight, order, startedAt + FrameTime(order.Frame)));
        }

        _ = FinishLaterAsync(player, fight, FrameTime(fight.FramesLeft), fight.StartClock(clock.GetUtcNow()));
    }

    internal async Task FinishAsync(GamePlayer player, PlayerBattle.Fight fight, CancellationToken cancellationToken)
    {
        var setup = fight.Setup;
        var battle = player.Battle;

        battle.End();
        battle.HeroSp = setup.OverLivings?.FirstOrDefault(living => living.LivingId == setup.PlayerLivingId)?.Sp ?? battle.HeroSp;

        var gp = fight.InCampaign && player.Campaign.WithoutGains ? 0 : setup.GpBonus;
        battle.GpToShow = gp;

        var levels = player.Profile.GainExperience(templates, gp, rules.Experience.DiscardAtMaxLevel.Value);

        _ = player.SendAsync(Opcode.BattleOver, BattlePackets.Over(fight));

        if (gp > 0)
        {
            _ = player.SendAsync(Opcode.PlayerInfo, playerPackets.Experience(player));
            _ = player.SendAsync(Opcode.ChatChannel, battlePackets.ExperienceGained(gp));
        }

        if (fight.LandId != 0)
        {
            _ = player.SendAsync(Opcode.ArmySerial, armyPackets.Serial(player));
        }

        _ = player.SendAsync(Opcode.BattleReport, BattlePackets.Victory(fight, gp));

        if (!fight.InCampaign)
        {
            _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Idle));
            _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Idle));

            if (fight.LandId != 0)
            {
                Occupy(player, fight.LandId);
            }

            await CreateUnlockedBuildingsAsync(player, levels, cancellationToken);
            return;
        }

        _ = player.SendAsync(Opcode.ArmySerial, armyPackets.Serial(player));
        _ = player.SendAsync(Opcode.ArmyPawnUpdated, new ArmyPawnUpdatedMsg());
        _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Idle));
        scriptPackets.OpenNode(player, fight.CampDataId, (int)CampaignNodeState.Destroyed);
        player.Campaign.Destroy(fight.CampDataId, Damage(setup, enemies: true), Damage(setup, enemies: false));
        _ = player.SendAsync(Opcode.CampaignArmy, ArmyPackets.CampaignPosition(player, (int)ArmyState.Idle));

        if (!player.Campaign.WithoutGains)
        {
            await DropQuestItemsAsync(player, fight.MapId, cancellationToken);
        }

        var opened = fight.OnVictory.Where(action => action.Type == CampaignActionType.NodeState && player.Campaign.IsOn(fight.MapId));

        foreach (var node in opened)
        {
            scriptPackets.OpenNode(player, node.CampDataId, node.State);
        }

        await CreateUnlockedBuildingsAsync(player, levels, cancellationToken);

        if (player.Campaign.Complete(Goal(fight)))
        {
            await CompleteCampaignAsync(player, cancellationToken);
        }

        logger.LogInformation(
            "Player {PlayerId} won battle {BattleId} on node {CampDataId} of map {MapId}: {Gp} GP ({Levels} levels up, now level {Grades})",
            player.PlayerId,
            fight.BattleId,
            fight.CampDataId,
            fight.MapId,
            gp,
            levels,
            player.Profile.Grades);
    }

    private IEnumerable<int> Goal(PlayerBattle.Fight fight) =>
        campaignNodes.Of(fight.MapId).FirstOrDefault(node => node.CampDataId == fight.CampDataId) is { Param3: { Length: > 0 } goal }
            ? goal.Split('|').Select(id => int.Parse(id, CultureInfo.InvariantCulture))
            : [];

    private static int Damage(CampaignScripts.ScriptAction setup, bool enemies)
    {
        var enemyIds = (setup.Soldiers ?? []).Where(soldier => soldier.Side == EnemySide).Select(soldier => soldier.LivingId)
            .Concat((setup.Heroes ?? []).Where(hero => hero.Side == EnemySide).Select(hero => hero.LivingId))
            .ToHashSet();

        return (setup.Orders ?? [])
            .SelectMany(order => order.Damages)
            .Where(damage => enemyIds.Contains(damage.LivingId) == enemies)
            .Sum(damage => damage.DamageValue);
    }

    private async Task CompleteCampaignAsync(GamePlayer player, CancellationToken cancellationToken)
    {
        var campaign = player.Campaign;
        var info = templates.All<CampaignInfo>().First(candidate => candidate.CampaignId == campaign.CampaignId);
        var report = rules.Campaigns;
        var gp = campaign.WithoutGains ? 0 : (int)((long)info.BaseGp * report.CompletionGpPercent.Value / 100);
        var levels = player.Profile.GainExperience(templates, gp, rules.Experience.DiscardAtMaxLevel.Value);

        _ = player.SendAsync(Opcode.PlayerInfo, playerPackets.Experience(player));
        _ = player.SendAsync(Opcode.CampaignReport, new CampaignReportMsg
        {
            Time = (int)(clock.GetUtcNow() - campaign.EnteredAt).TotalSeconds,
            WoundValue = campaign.DamageDealt,
            HurtValue = campaign.DamageTaken,
            FailedCount = 0,
            WoundAppraisal = report.WoundAppraisal.Value,
            HurtAppraisal = report.HurtAppraisal.Value,
            FailedAppraisal = report.FailedAppraisal.Value,
            TotalAppraisal = report.TotalAppraisal.Value,
            Batter = 0,
            teamJoin = 0,
            friendJoin = 0,
            vipJoin = 0,
            propJoin = 0,
            otherJoin = 0,
            TotalGp = gp,
            PetGp = 0,
        });

        var rank = new RankListRspMsg();
        rank.RankInfoes.Add(new RankMsg { UserId = player.PlayerId, CampaignId = campaign.CampaignId, Rank = report.TotalAppraisal.Value });
        _ = player.SendAsync(Opcode.CampaignRank, rank);
        _ = player.SendAsync(Opcode.ChatChannel, battlePackets.ExperienceGained(gp));

        if (!campaign.WithoutGains)
        {
            campaign.OfferCards();
            _ = player.SendAsync(Opcode.CampaignCards, new CampaignCardsMsg
            {
                SceneType = SingleCampaignScene,
                CardCount = report.CardCount.Value,
                PayCardCount = report.PayCardCount.Value,
                Price = info.CardPayment,
            });
        }

        var campaignId = campaign.CampaignId.ToString(CultureInfo.InvariantCulture);
        var counted = player.Quests.Count(templates, QuestConditionType.CompleteCampaign, para1 => para1 == campaignId, 1);

        if (counted.Count > 0)
        {
            _ = player.SendAsync(Opcode.QuestUpdated, questPackets.Updated(player, counted));
        }

        _ = player.SendAsync(Opcode.CampaignBuffer, new CampaignBufferMsg { ArmyId = player.PlayerId });
        _ = player.SendAsync(Opcode.ArmySerial, armyPackets.Serial(player));
        _ = player.SendAsync(Opcode.ArmySerial, armyPackets.Serial(player));
        _ = player.SendAsync(Opcode.MapUpdated, armyPackets.Updated(player, (int)ArmyState.Idle));

        if (dailyGuide.Count(player, LeedType.SingleCampaign) is { } raised)
        {
            _ = player.SendAsync(Opcode.ChatChannel, raised);
        }

        await CreateUnlockedBuildingsAsync(player, levels, cancellationToken);

        logger.LogInformation(
            "Player {PlayerId} completed campaign {CampaignId}: {Gp} GP, {Dealt} damage dealt, {Taken} taken",
            player.PlayerId,
            campaign.CampaignId,
            gp,
            campaign.DamageDealt,
            campaign.DamageTaken);
    }

    private void Occupy(GamePlayer player, int landId)
    {
        var land = lands.All.Single(land => land.Id == landId);

        player.Lands.Occupy(landId, clock.GetUtcNow().UtcDateTime);

        var sonType = templates.Get<MapPhysicsTempInfo>(land.TemplateId).SonType.ToString(CultureInfo.InvariantCulture);
        var counted = player.Quests.Count(templates, QuestConditionType.OccupyLand, para1 => para1 == sonType, 1);

        if (counted.Count > 0)
        {
            _ = player.SendAsync(Opcode.QuestUpdated, questPackets.Updated(player, counted));
        }

        var raised = dailyGuide.Count(player, LeedType.NaturalMine);

        _ = player.SendAsync(Opcode.CastleUpdate, CastlePackets.Resources(player));
        _ = player.SendAsync(Opcode.CastleLands, OuterCityPackets.Lands(player, lands, templates, rules.OuterCity));
        _ = player.SendAsync(Opcode.MapUpdated, new MapUpdatedMsg
        {
            UpdatedType = (int)MapUpdateType.WildLand,
            WildLand = OuterCityPackets.WildLand(land, OuterCityPackets.CreateDate(clock), player),
        });

        if (raised is not null)
        {
            _ = player.SendAsync(Opcode.ChatChannel, raised);
        }

        logger.LogInformation("Player {PlayerId} occupied land {LandId} at ({PosX}, {PosY})", player.PlayerId, landId, land.PosX, land.PosY);
    }

    private async Task DropQuestItemsAsync(GamePlayer player, int mapId, CancellationToken cancellationToken)
    {
        foreach (var drop in rules.Quests.BattleDrops.Value.Where(drop => drop.MapId == mapId && player.Quests.FindAccepted(drop.QuestId) is not null))
        {
            var itemId = drop.ItemId.ToString(CultureInfo.InvariantCulture);
            var needed = templates.All<QuestConditionInfo>()
                .Where(condition => condition.TemplateId == drop.QuestId && condition.Para1 == itemId)
                .Select(condition => condition.Para2)
                .DefaultIfEmpty(0)
                .Max();

            if (player.Items.CountInBag(drop.ItemId) >= needed || random.Next(100) >= drop.ChancePercent
                || templates.Find<ItemTempInfo>(drop.ItemId) is not { } template)
            {
                continue;
            }

            var (stacked, left) = player.Items.AddToStacks(drop.ItemId, drop.Count, Math.Max(1, template.MaxCount));
            var moved = new ItemMovedListMsg();
            moved.Moveds.AddRange(stacked.Select(item => itemPackets.Moved(player.PlayerId, item, isNew: true)));

            if (left > 0)
            {
                await using var scope = scopes.CreateAsyncScope();

                if (await scope.ServiceProvider.GetRequiredService<ItemCreator>().CreateInBagAsync(player, template, left, rules.Items.QuestRewardsBound.Value, cancellationToken) is { } created)
                {
                    moved.Moveds.Add(itemPackets.Moved(player.PlayerId, created, isNew: true));
                }
            }

            if (moved.Moveds.Count == 0)
            {
                continue;
            }

            var items = rules.Items;
            _ = player.SendAsync(Opcode.ItemMoved, moved);
            _ = player.SendAsync(Opcode.ChatChannel, new ChatChannelMsg
            {
                Channel = SystemChatChannel,
                EncodeMsg = string.Format(
                    CultureInfo.InvariantCulture,
                    items.ObtainedMessage.Value,
                    string.Format(CultureInfo.InvariantCulture, items.ObtainedItemFormat.Value, template.TemplateName, drop.Count)),
            });
        }
    }

    private async Task CreateUnlockedBuildingsAsync(GamePlayer player, int levels, CancellationToken cancellationToken)
    {
        if (levels <= 0)
        {
            return;
        }

        await using var scope = scopes.CreateAsyncScope();
        var queues = player.BuildQueue.All.Count;
        var created = await scope.ServiceProvider.GetRequiredService<BuildingCreator>().CreateUnlockedByLevelAsync(player, cancellationToken);

        if (created.Count > 0)
        {
            _ = player.SendAsync(Opcode.BuildingInfoList, BuildingPackets.Changed(player, created));
        }

        if (player.BuildQueue.All.Count != queues)
        {
            _ = player.SendAsync(Opcode.BuildingOrderSend, queuePackets.List(player));
        }
    }

    private static TimeSpan FrameTime(double frames) => TimeSpan.FromSeconds(frames / PlayerBattle.Fight.FramesPerSecond);

    private async Task FinishLaterAsync(GamePlayer player, PlayerBattle.Fight fight, TimeSpan delay, CancellationToken stopped)
    {
        try
        {
            await Task.Delay(delay, clock, stopped);
            await player.Lock.WaitAsync(stopped);

            try
            {
                if (player.Battle.Current == fight && !fight.Paused && player.Session is not null)
                {
                    await FinishAsync(player, fight, CancellationToken.None);
                }
            }
            finally
            {
                player.Lock.Release();
            }
        }
        catch (OperationCanceledException) when (stopped.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not finish battle {BattleId} of player {PlayerId}", fight.BattleId, player.PlayerId);
        }
    }
}
