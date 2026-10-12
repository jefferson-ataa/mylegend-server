using System.Text.Json;
using System.Text.Json.Serialization;

namespace Game.Server.Infrastructure;

public sealed record GameRules(
    GameRules.GoldRules Gold,
    GameRules.BuildingUnlockRules BuildingUnlocks,
    GameRules.StarterKitRules StarterKit,
    GameRules.StarterKitRules NewAccountKit,
    GameRules.TutorialRules Tutorial,
    GameRules.TrainingCampaignRules TrainingCampaign,
    GameRules.QuestRules Quests,
    GameRules.ExperienceRules Experience,
    GameRules.HeroRules Hero,
    GameRules.ArmyRules Army,
    GameRules.OuterCityRules OuterCity,
    GameRules.ItemRules Items,
    GameRules.CampaignRules Campaigns,
    GameRules.TechnologyRules Technology,
    GameRules.BuildQueueRules BuildQueue,
    GameRules.TaxRules Taxes,
    GameRules.AlchemyRules Alchemy,
    GameRules.DailyGuideRules DailyGuide,
    GameRules.SoulRefiningRules SoulRefining)
{
    public const string FileName = "game-rules.json";

    private static readonly string[] Statuses = ["observed", "confirmed", "inferred", "choice"];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static GameRules Load(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);

            foreach (var section in document.RootElement.EnumerateObject())
            {
                foreach (var rule in section.Value.EnumerateObject())
                {
                    var status = rule.Value.TryGetProperty("status", out var value) ? value.GetString() : null;

                    if (!Statuses.Contains(status))
                    {
                        throw new InvalidOperationException(
                            $"Game rule {section.Name}.{rule.Name} has status '{status}'; expected one of {string.Join(", ", Statuses)}");
                    }
                }
            }

            return document.Deserialize<GameRules>(JsonOptions) ?? throw new InvalidOperationException("The file is empty");
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException)
        {
            throw new InvalidOperationException($"Could not load the game rules from {path}: {ex.Message}", ex);
        }
    }

    public static GameRules LoadDefault() => Load(Path.Combine(AppContext.BaseDirectory, "Data", FileName));

    public sealed record Rule<T>(T Value, string Status, string Description, string Source);

    public sealed record GoldRules(Rule<int> BaseMax, Rule<bool> DepotRaisesMax, Rule<bool> AccruesOffline);

    public sealed record BuildingUnlockRules(
        Rule<int> DepotPlayerLevel,
        Rule<int> SeminaryPlayerLevel,
        Rule<int> RefineryPlayerLevel,
        Rule<int> NewBuildingProperty1,
        Rule<int> NewBuildingProperty2);

    public sealed record StarterKitRules(
        Rule<int> Sex,
        Rule<int> Pic,
        Rule<int> Camp,
        Rule<int> Job,
        Rule<int> Grades,
        Rule<int> Gp,
        Rule<int> GiftToken,
        Rule<int> Weary,
        Rule<int> NoviceProcess,
        Rule<string> QuestSiteHex,
        Rule<int> CastleMapBase,
        Rule<int> CastleOriginX,
        Rule<int> CastleOriginY,
        Rule<int> CastleType,
        Rule<int> CastleState,
        Rule<int> CastleLeftEnergy,
        Rule<int> Gold,
        Rule<int> Crystals,
        Rule<IReadOnlyList<StarterBuilding>> Buildings);

    public sealed record StarterBuilding(int TemplateId, int Property1, int Property2);

    public sealed record TutorialRules(Rule<IReadOnlyList<int>> InitialCastleBuildings, Rule<bool> NoviceProcessOnlyForward, Rule<int> SpecialBattleBeforeNovice);

    public sealed record SoulRefiningRules(Rule<int> DiamondsPerUse, Rule<int> MaxDiamonds, Rule<int> ResetHour);

    public sealed record DailyGuideRules(
        Rule<int> ResetHour,
        Rule<string> RaisedMessage,
        Rule<IReadOnlyList<int>> BoxPoints,
        Rule<bool> RewardsBound,
        Rule<bool> GoldCappedByMax);

    public sealed record AlchemyRules(
        Rule<int> MinPlayerLevel,
        Rule<int> DailyCount,
        Rule<int> DiamondsPerUse,
        Rule<int> MaxDiamonds,
        Rule<int> TownHallMultiplier,
        Rule<int> RefineryMultiplier,
        Rule<int> ResetHour,
        Rule<bool> GoldCappedByMax);

    public sealed record TaxRules(
        Rule<int> MinPlayerLevel,
        Rule<int> TownHallMultiplier,
        Rule<int> RefineryMultiplier,
        Rule<int> CooldownSeconds,
        Rule<int> ResetHour,
        Rule<bool> GoldCappedByMax);

    public sealed record BuildQueueRules(Rule<int> QuickSecondsPerDiamond, Rule<int> MaxBuildingQueues, Rule<int> ExtraQueuePrice);

    public sealed record TechnologyRules(Rule<bool> SoldierEffectsArePercent);

    public sealed record CampaignRules(
        Rule<int> WearyCost, Rule<string> EnteredMessage, Rule<int> FogCellHeight, Rule<int> RoomCreatedType,
        Rule<bool> GoldCappedByMax,
        Rule<int> CompletionGpPercent,
        Rule<int> WoundAppraisal,
        Rule<int> HurtAppraisal,
        Rule<int> FailedAppraisal,
        Rule<int> TotalAppraisal,
        Rule<int> PatrolIntervalSeconds,
        Rule<int> WearyMax,
        Rule<int> WearyDailyRecharge,
        Rule<int> WearyRechargeHour,
        Rule<int> WearyDailyPotionLimit,
        Rule<int> CardCount,
        Rule<int> PayCardCount,
        Rule<bool> CardsBound);

    public sealed record TrainingCampaignRules(
        Rule<int> MaxNoviceProcess,
        Rule<int> FirstMapId,
        Rule<int> SecondMapId,
        Rule<int> SecondMapFromNoviceProcess,
        Rule<int> FirstMapStartX,
        Rule<int> FirstMapStartY,
        Rule<int> SecondMapStartX,
        Rule<int> SecondMapStartY,
        Rule<int> FirstMapRoomCreatedType,
        Rule<int> SecondMapRoomCreatedType);

    public sealed record ExperienceRules(Rule<bool> DiscardAtMaxLevel, Rule<string> GainedMessage);

    public sealed record ItemRules(
        Rule<string> BeginDate,
        Rule<int> GeneralBagSize,
        Rule<bool> CollectedItemsBound,
        Rule<string> CollectedMessage,
        Rule<bool> QuestRewardsBound,
        Rule<string> ObtainedMessage,
        Rule<string> ObtainedItemFormat,
        Rule<string> ObtainedSeparator,
        Rule<bool> PackGoldCappedByMax,
        Rule<string> ObtainedGoldFormat,
        Rule<string> ObtainedGiftTokenFormat,
        Rule<IReadOnlyList<int>> RandomSkillAttributeTypes,
        Rule<IReadOnlyList<int>> RandomSkillLevels);

    public sealed record OuterCityRules(Rule<string> LandNameFormat, Rule<bool> LandsYieldGold);

    public sealed record ArmyRules(Rule<bool> RecruitCostsGold, Rule<string> RecruitedMessage);

    public sealed record HeroRules(
        Rule<IReadOnlyList<HeroGrowth>> GrowthByJob,
        Rule<int> AttackPerPower,
        Rule<int> DefencePerPower,
        Rule<int> DefencePerAgility,
        Rule<int> MagicAttackPerIntellect,
        Rule<int> MagicDefencePerAgility,
        Rule<int> MagicDefencePerIntellect,
        Rule<int> LivePerPhysique,
        Rule<int> LivePerGrade,
        Rule<int> ArmyHomeOffsetX,
        Rule<int> ArmyHomeOffsetY,
        Rule<int> ArmyType);

    public sealed record HeroGrowth(int Job, int Power, int Agility, int Intellect, int Physique, int Captain);

    public sealed record QuestRules(
        Rule<bool> EnforceEndDate,
        Rule<bool> RewardGoldCappedByMax,
        Rule<bool> ItemConditionsConsumeItems,
        Rule<IReadOnlyList<QuestDrop>> BattleDrops,
        Rule<int> RepeatResetHour);

    public sealed record QuestDrop(int QuestId, int ItemId, int MapId, int Count, int ChancePercent);
}
