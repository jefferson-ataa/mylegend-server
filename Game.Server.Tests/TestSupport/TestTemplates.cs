using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Database.Templates.Newbie;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Tests.TestSupport;

internal static class TestTemplates
{
    internal static readonly BuildingTempInfo[] Buildings =
    [
        Building(90101, 9, next: 90102, playerGrades: 1, gold: 0, time: 0, property1: 120),
        Building(90102, 9, next: 90103, playerGrades: 2, gold: 200, time: 10, property1: 280),
        Building(90103, 9, next: 90104, playerGrades: 3, gold: 300, time: 15, property1: 440),
        Building(90104, 9, next: 90105, playerGrades: 4, gold: 400, time: 27, property1: 600),
        Building(40201, 4, next: 40202, pre: "90101"),
        Building(40202, 4, next: 40203, pre: "90102", gold: 130, time: 10, unlocks: 120101),
        Building(120101, 12, next: 120102, pre: "90101", property2: 900),
        Building(30101, 3, next: 30102, pre: "90101", property2: 450000),
        Building(50101, 5, next: 50102, pre: "90101", unlocks: 130400),
        Building(10101, 1, next: 10102, pre: "90101", property1: 140),
        Building(130400, 13, next: 130401, property1: 1104),
        Building(130401, 13, next: 130402, pre: "50101", crystals: 50, time: 30, property1: 1104),
        Building(130403, 13, next: 130404, pre: "50103", crystals: 70, time: 90, property1: 1104),
        Building(142003, 14, next: 142004, pre: "50103", property1: 1120),
        Building(144502, 14, next: 144503, pre: "50102", property1: 1145),
    ];

    internal static readonly int[] NewbieNodeIds = [11000, 24000, 25500, 26000, 27000];

    internal static readonly MapInfo[] Maps =
    [
        new() { RowNumber = 1, Id = 10001, CampaignId = 1, MapName = "Trilhas de Llane", Width = 2000, Height = 1500 },
        new() { RowNumber = 2, Id = 10002, CampaignId = 1, MapName = "Trilhas de Llane", Width = 2000, Height = 1500 },
        new() { RowNumber = 3, Id = 1011, CampaignId = 1001, MapName = "Toca dos Lobos", MinLevel = 5, MaxLevel = 7, Width = 2000, Height = 2000 },
    ];

    internal static readonly QuestTempInfo[] Quests =
    [
        Quest(1, 10),
        Quest(2, 20, pre: "10", endDate: new DateTime(2000, 1, 1)),
        Quest(3, 30, pre: "10", gold: 1000, crystals: 50),
        Quest(4, 40, pre: "30"),
        Quest(5, 81, needBuilding: 40202),
        Quest(6, 82, needBuilding: 90103),
        Quest(7, 187, minLevel: 15),
        Quest(8, 300, isRepeat: true, repeatMax: 2),
        Quest(9, 400, isLeague: true),
        Quest(10, 500, pre: "999"),
        Quest(11, 600, gp: 20000),
        Quest(12, 52),
        Quest(13, 60),
        Quest(12, 45, pre: "40", gold: 1000, gp: 6000),
        Quest(13, 50, pre: "45", gold: 1000, gp: 4000),
        Quest(14, 51, pre: "50", gold: 1000, gp: 3000),
        Quest(15, 70, gp: 2000),
        Quest(16, 90, gp: 3000),
    ];

    internal static readonly QuestConditionInfo[] QuestConditions =
    [
        new() { RowNumber = 1, TemplateId = 10, CondictionType = 23, Para1 = "11600" },
        new() { RowNumber = 2, TemplateId = 30, CondictionType = 23, Para1 = "13000" },
        new() { RowNumber = 3, TemplateId = 40, CondictionType = 2, Para1 = "901", Para2 = 3 },
        new() { RowNumber = 4, TemplateId = 40, CondictionType = 3, Para1 = "1", Para2 = 200 },
        new() { RowNumber = 5, TemplateId = 81, CondictionType = 2, Para1 = "402", Para2 = 2 },
        new() { RowNumber = 6, TemplateId = 82, CondictionType = 27, Para1 = "2100001", Para2 = 8 },
        new() { RowNumber = 7, TemplateId = 500, CondictionType = 999 },
        new() { RowNumber = 8, TemplateId = 600, CondictionType = 23, Para1 = "0" },
        new() { RowNumber = 31, TemplateId = 45, CondictionType = 23, Para1 = "18000", Para2 = 1 },
        new() { RowNumber = 32, TemplateId = 50, CondictionType = 23, Para1 = "19000", Para2 = 1 },
        new() { RowNumber = 33, TemplateId = 51, CondictionType = 2, Para1 = "901", Para2 = 2 },
        new() { RowNumber = 34, TemplateId = 52, CondictionType = 3, Para1 = "1", Para2 = 200 },
        new() { RowNumber = 35, TemplateId = 60, CondictionType = 7, Para1 = "2006", Para2 = 2 },
        new() { RowNumber = 36, TemplateId = 70, CondictionType = 14, Para1 = "1001", Para2 = 1 },
        new() { RowNumber = 37, TemplateId = 90, CondictionType = 27, Para1 = "2100001", Para2 = 8 },
        new() { RowNumber = 38, TemplateId = 300, CondictionType = 23, Para1 = "0", Para2 = 1 },
    ];

    internal static readonly UpGradeTempInfo[] Upgrades =
    [
        .. new[] { 0, 3000, 4000, 5000, 6000, 7000, 8000, 9000, 10800, 14000 }
            .Select((data, index) => new UpGradeTempInfo { RowNumber = index + 1, Id = 30001 + index, Types = 3, Grades = index + 1, Data = data }),
        new() { RowNumber = 11, Id = 10102, Types = 1, Grades = 2, Data = 16 },
    ];

    internal static readonly MapPhysicsTempInfo[] Lands =
    [
        new() { RowNumber = 1, TemplateId = 200408, MapPhysicsTempName = "Mina de Ouro", MasterType = 20, SonType = 2006, Grades = 8, RefreshTime = 43200, Property4 = 600 },
        new() { RowNumber = 2, TemplateId = 200409, MapPhysicsTempName = "Mina de Ouro", MasterType = 20, SonType = 2006, Grades = 9, RefreshTime = 43200, Property4 = 680 },
        new() { RowNumber = 3, TemplateId = 200410, MapPhysicsTempName = "Mina de Ouro", MasterType = 20, SonType = 2006, Grades = 10, RefreshTime = 43200, Property4 = 760 },
    ];

    internal static readonly PawnTempInfo[] Pawns =
    [
        new() { RowNumber = 1, TemplateId = 10101, MasterType = 1, SonType = 101, Level = 1, PawnName = "Lanceiro", GoldConsume = 2, NeedBuilding = 40201, NeedPopulation = 1, Live = 323, Attack = 64, Defence = 50, MagicAttack = 0, MagicDefence = 40, ForceHit = 64, Parry = 0 },
        new() { RowNumber = 2, TemplateId = 10102, MasterType = 1, SonType = 101, Level = 2, PawnName = "Lanceiro", GoldConsume = 2, NeedBuilding = 40201, NeedPopulation = 1, Live = 400, Attack = 80, Defence = 60 },
        new() { RowNumber = 3, TemplateId = 10201, MasterType = 2, SonType = 102, Level = 1, PawnName = "Arqueiro", GoldConsume = 3, NeedBuilding = 40204, NeedPopulation = 1, Live = 250, Attack = 70, Defence = 30 },
    ];

    internal static readonly ItemTempInfo[] Items =
    [
        new() { RowNumber = 1, TemplateId = 1011002, TemplateName = "Espada dos Espadachins", MasterType = 1, SonType = 101, Sexs = 2, Job = "1", MaxCount = 1, DefaultSkill = "70102", RandomSkillCount = 1 },
        new() { RowNumber = 2, TemplateId = 1012002, TemplateName = "Arco Huno do Santuário", MasterType = 1, SonType = 101, Sexs = 2, Job = "2", NeedGrades = 1, MaxCount = 1, Attack = 24, Avata = "/hunter_arms002", DefaultSkill = "70202", RandomSkillCount = 1 },
        new() { RowNumber = 3, TemplateId = 1013002, TemplateName = "Bastão do Santuário", MasterType = 1, SonType = 101, Sexs = 2, Job = "3", MaxCount = 1, DefaultSkill = "70302", RandomSkillCount = 1 },
        new() { RowNumber = 4, TemplateId = 1042002, TemplateName = "Casaco de Batalha", MasterType = 1, SonType = 104, Sexs = 2, Job = "2", NeedGrades = 1, MaxCount = 1, Defence = 19, MagicDefence = 19, Avata = "/hunter_body023", DefaultSkill = "70402", RandomSkillCount = 1 },
        new() { RowNumber = 5, TemplateId = 1070002, TemplateName = "Anel Verde", MasterType = 1, SonType = 107, Sexs = 2, Job = "0", NeedGrades = 3, MaxCount = 1, Live = 30, RandomSkillCount = 1 },
        new() { RowNumber = 6, TemplateId = 2060201, TemplateName = "Pacote do Nv. 5", MasterType = 2, SonType = 298, Job = "2", NeedGrades = 5, MaxCount = 1, Property1 = 90205 },
        new() { RowNumber = 7, TemplateId = 2060202, TemplateName = "Pacote do Nv. 10", MasterType = 2, SonType = 298, Job = "2", NeedGrades = 10, MaxCount = 1, Property1 = 90210 },
        new() { RowNumber = 11, TemplateId = 2040101, TemplateName = "Gema da Sorte Nv. 1", MasterType = 2, SonType = 204, Job = "0", NeedGrades = 1, MaxCount = 999, Property1 = 10 },
        new() { RowNumber = 12, TemplateId = 2100001, TemplateName = "Dente do Lobo", MasterType = 2, SonType = 210, Job = "0", NeedGrades = 1, MaxCount = 999 },
        new() { RowNumber = 9, TemplateId = 2030501, TemplateName = "Poção de Energia Básico", MasterType = 2, SonType = 203, Job = "0", NeedGrades = 1, MaxCount = 999, Property1 = 5, Property2 = 10 },
        new() { RowNumber = 10, TemplateId = 2030503, TemplateName = "Poção de Energia Avançado", MasterType = 2, SonType = 203, Job = "0", NeedGrades = 1, MaxCount = 999, Property1 = 5, Property2 = 50 },
        new() { RowNumber = 8, TemplateId = 1080002, TemplateName = "Emblema Brilhante", MasterType = 1, SonType = 108, Sexs = 2, Job = "1,2", NeedGrades = 8, MaxCount = 1, Attack = 12, RandomSkillCount = 1 },
        new() { RowNumber = 14, TemplateId = 1120101, TemplateName = "Traje de Festa", MasterType = 1, SonType = 112, Sexs = 2, Job = "0", MaxCount = 1 },
        new() { RowNumber = 13, TemplateId = 1090101, TemplateName = "Asas de Anjo", MasterType = 1, SonType = 109, Sexs = 2, Job = "0", MaxCount = 1 },
        new() { RowNumber = 15, TemplateId = 2031002, TemplateName = "Esfera de Espírito Médio", MasterType = 2, SonType = 203, Job = "0", MaxCount = 999, Property1 = 3 },
        new() { RowNumber = 16, TemplateId = 2170001, TemplateName = "1 Rosa", MasterType = 2, SonType = 217, Job = "0", MaxCount = 999 },
    ];

    internal static readonly LeedTempInfo[] Leeds =
    [
        new() { RowNumber = 1, TemplateId = 1, Title = "Login Diário", PassCount = 1, Num = 5, Sort = 1 },
        new() { RowNumber = 2, TemplateId = 4, Title = "Concluir Mapa Singleplayer", PassCount = 1, Num = 5, Sort = 1 },
        new() { RowNumber = 3, TemplateId = 5, Title = "Concuilr Mapa Multiplayer", PassCount = 1, Num = 5, Sort = 6 },
        new() { RowNumber = 4, TemplateId = 8, Title = "Contribuir à Guilda", PassCount = 1, Num = 5, Sort = 2 },
        new() { RowNumber = 5, TemplateId = 9, Title = "Ocupar Mina Natural", PassCount = 1, Num = 5, Sort = 1 },
        new() { RowNumber = 6, TemplateId = 10, Title = "Saquear Jogador", PassCount = 1, Num = 5, Sort = 1 },
        new() { RowNumber = 7, TemplateId = 12, Title = "Orar na Guilda", PassCount = 2, Num = 5, Sort = 2 },
        new() { RowNumber = 8, TemplateId = 13, Title = "Participar da Arena", PassCount = 3, Num = 5, Sort = 9 },
        new() { RowNumber = 9, TemplateId = 15, Title = "Consumir diamantes/ diamantes não vinculados", PassCount = 1, Num = 10, Sort = 1 },
        new() { RowNumber = 10, TemplateId = 16, Title = "Falar no Canal Global", PassCount = 1, Num = 5, Sort = 1 },
        new() { RowNumber = 11, TemplateId = 17, Title = "Adquirir Cosmos", PassCount = 1, Num = 5, Sort = 10 },
        new() { RowNumber = 12, TemplateId = 18, Title = "Atacar Chefão Global", PassCount = 1, Num = 5, Sort = 6 },
        new() { RowNumber = 13, TemplateId = 19, Title = "Desafiar Jogador", PassCount = 10, Num = 10, Sort = 4 },
        new() { RowNumber = 14, TemplateId = 20, Title = "Completar Missões Diárias", PassCount = 3, Num = 5, Sort = 1 },
        new() { RowNumber = 15, TemplateId = 22, Title = "Entrar no Santuário", PassCount = 1, Num = 5, Sort = 7 },
        new() { RowNumber = 16, TemplateId = 23, Title = "Entrar no Labirinto", PassCount = 1, Num = 5, Sort = 8 },
        new() { RowNumber = 17, TemplateId = 24, Title = "Missão Recompensada", PassCount = 5, Num = 5, Sort = 5 },
        new() { RowNumber = 18, TemplateId = 25, Title = "Colheita da Fazenda", PassCount = 1, Num = 3, Sort = 3 },
        new() { RowNumber = 19, TemplateId = 27, Title = "Entrar no Campo de Batalha", PassCount = 1, Num = 5, Sort = 11 },
        new() { RowNumber = 20, TemplateId = 28, Title = "Entrar na Torre do Julgamento", PassCount = 1, Num = 5, Sort = 12 },
        new() { RowNumber = 21, TemplateId = 33, Title = "Ativar Roleta da Benção", PassCount = 1, Num = 2, Sort = 13 },
    ];

    internal static readonly ConfigInfo[] Configs =
    [
        new() { RowNumber = 15, ConfigName = "RefiningSoul_Grades", ConfigValue = "24" },
        new() { RowNumber = 16, ConfigName = "RefiningSoul_Count", ConfigValue = "20" },
        new() { RowNumber = 17, ConfigName = "RefiningSoul_ArmyHouseMut", ConfigValue = "500" },
        new() { RowNumber = 18, ConfigName = "RefiningSoul_PeopleMut", ConfigValue = "500" },
    ];

    internal static readonly LeedDropInfo[] LeedDrops =
    [
        new() { RowNumber = 1, Site = 1, ItemId = 2031002, Count = 5 },
        new() { RowNumber = 3, Site = 3, ItemId = 2170001, Count = 1 },
        new() { RowNumber = 4, Site = 3, ItemId = -100, Count = 50000 },
        new() { RowNumber = 5, Site = 3, ItemId = -300, Count = 50000 },
    ];

    internal static readonly QuestGoods[] TutorialQuestGoods =
    [
        new() { RowNumber = 1, TemplateId = 50, RewardItemID = 1041002, RewardItemCount = 1, ToJob = 1 },
        new() { RowNumber = 2, TemplateId = 50, RewardItemID = 1042002, RewardItemCount = 1, ToJob = 2 },
        new() { RowNumber = 3, TemplateId = 50, RewardItemID = 1043002, RewardItemCount = 1, ToJob = 3 },
        new() { RowNumber = 4, TemplateId = 45, RewardItemID = 2060101, RewardItemCount = 1, ToJob = 1 },
        new() { RowNumber = 5, TemplateId = 45, RewardItemID = 2060201, RewardItemCount = 1, ToJob = 2 },
        new() { RowNumber = 6, TemplateId = 45, RewardItemID = 2060301, RewardItemCount = 1, ToJob = 3 },
    ];

    internal static readonly GradeDropInfo[] GradeDrops =
    [
        new() { RowNumber = 36, DropId = 90205, Grade = 5, TemplateId = -100, Data = 3000, Job = 2 },
        new() { RowNumber = 37, DropId = 90205, Grade = 5, TemplateId = -500, Data = 2, Job = 2 },
        new() { RowNumber = 38, DropId = 90205, Grade = 5, TemplateId = 2060202, Data = 1, Job = 2 },
        new() { RowNumber = 39, DropId = 90205, Grade = 5, TemplateId = 1080002, Data = 1, Job = 2 },
        new() { RowNumber = 40, DropId = 90205, Grade = 5, TemplateId = 1070002, Data = 1, Job = 2 },
    ];

    internal static readonly EffectTempInfo[] Effects =
    [
        new() { RowNumber = 4, TemplateId = 1104, PropertyType1 = 104, Property1 = 60 },
        new() { RowNumber = 7, TemplateId = 1120, PropertyType1 = 120, Property1 = 5 },
        new() { RowNumber = 18, TemplateId = 1145, PropertyType1 = 145, Property1 = 20 },
    ];

    internal static readonly SkillPropertyTempInfo[] SkillProperties =
    [
        new() { RowNumber = 311, TemplateId = 70202, AddType = true, Agility = 2 },
        new() { RowNumber = 511, TemplateId = 70402, AddType = true, Captain = 2 },
        new() { RowNumber = 713, TemplateId = 70604, AddType = true, Attack = 9 },
    ];

    internal static readonly GameHeroTempInfo[] Heroes =
    [
        new() { RowNumber = 1, TemplateId = 1, HeroType = 1, Job = 1, Sexs = 1, Power = 5, Agility = 1, Intellect = 1, Captain = 100, Physique = 5, Live = 90, ForceHit = 10, Parry = 10, SkillScript = "10711,10811" },
        new() { RowNumber = 2, TemplateId = 2, HeroType = 1, Job = 2, Sexs = 1, Power = 5, Agility = 1, Intellect = 1, Captain = 100, Physique = 5, Live = 90, ForceHit = 100, Parry = 10, SkillScript = "20711,20811" },
        new() { RowNumber = 3, TemplateId = 3, HeroType = 1, Job = 3, Sexs = 1, Power = 1, Agility = 1, Intellect = 5, Captain = 100, Physique = 5, Live = 90, ForceHit = 10, Parry = 10, SkillScript = "30711,30811" },
        new() { RowNumber = 6, TemplateId = 6, HeroType = 1, Job = 3, Sexs = 0, Power = 1, Agility = 1, Intellect = 5, Captain = 100, Physique = 5, Live = 90, ForceHit = 10, Parry = 10, SkillScript = "30711,30811" },
    ];

    internal static readonly CampaignInfo[] Campaigns =
    [
        new() { RowNumber = 1, CampaignId = 1, CampaignName = "Mapa Iniciante", Capacity = 1 },
        new() { RowNumber = 2, CampaignId = 1001, CampaignName = "Toca dos Lobos", MinLevel = 5, MaxLevel = 7, Capacity = 1, BaseGp = 600, Item = "1080003,1080013,1080002,1080012,2040101" },
    ];

    internal static TemplateCatalog Catalog(IEnumerable<BuildingTempInfo>? buildings = null, IEnumerable<QuestGoods>? questGoods = null)
    {
        using var context = new TemplateDbContext(new DbContextOptionsBuilder<TemplateDbContext>()
            .UseSqlServer("Server=model-only;Database=model-only;")
            .Options);

        var rows = (buildings ?? Buildings)
            .Select((building, index) =>
            {
                building.RowNumber = index + 1;
                return (object)building;
            })
            .ToList();

        var nodes = NewbieNodeIds
            .Select((nodeId, index) => (object)new NewbieNode { RowNumber = index + 1, NodeId = nodeId })
            .ToList();

        var catalog = new TemplateCatalog();
        catalog.Load(context.Model, context.Model.GetEntityTypes().ToDictionary(
            entity => entity.ClrType,
            entity => entity.ClrType == typeof(BuildingTempInfo) ? rows
                : entity.ClrType == typeof(NewbieNode) ? nodes
                : entity.ClrType == typeof(MapInfo) ? [.. Maps]
                : entity.ClrType == typeof(CampaignInfo) ? [.. Campaigns]
                : entity.ClrType == typeof(QuestTempInfo) ? [.. Quests]
                : entity.ClrType == typeof(QuestConditionInfo) ? [.. QuestConditions]
                : entity.ClrType == typeof(UpGradeTempInfo) ? [.. Upgrades]
                : entity.ClrType == typeof(GameHeroTempInfo) ? [.. Heroes]
                : entity.ClrType == typeof(PawnTempInfo) ? [.. Pawns]
                : entity.ClrType == typeof(MapPhysicsTempInfo) ? [.. Lands]
                : entity.ClrType == typeof(ItemTempInfo) ? [.. Items]
                : entity.ClrType == typeof(SkillPropertyTempInfo) ? [.. SkillProperties]
                : entity.ClrType == typeof(QuestGoods) ? [.. questGoods ?? []]
                : entity.ClrType == typeof(GradeDropInfo) ? [.. GradeDrops]
                : entity.ClrType == typeof(EffectTempInfo) ? [.. Effects]
                : entity.ClrType == typeof(LeedTempInfo) ? [.. Leeds]
                : entity.ClrType == typeof(LeedDropInfo) ? [.. LeedDrops]
                : entity.ClrType == typeof(ConfigInfo) ? [.. Configs]
                : (IReadOnlyList<object>)[]));

        return catalog;
    }

    private static QuestTempInfo Quest(
        int rowNumber,
        int templateId,
        string pre = "",
        int minLevel = 1,
        int needBuilding = 0,
        bool isRepeat = false,
        bool isLeague = false,
        DateTime? endDate = null,
        int gold = 0,
        int crystals = 0,
        int gp = 1000,
        int repeatMax = 0) =>
        new()
        {
            RowNumber = rowNumber,
            TemplateId = templateId,
            PreQuestId = pre,
            NeedMinLevel = minLevel,
            NeedMaxLevel = 100,
            NeedBuildingTemp = needBuilding,
            IsRepeat = isRepeat,
            RepeatMax = repeatMax,
            IsLeague = isLeague,
            StartDate = new DateTime(2000, 1, 1),
            EndDate = endDate ?? new DateTime(2050, 1, 1),
            RewardGold = gold,
            RewardCrystal = crystals,
            RewardPlayGP = gp,
        };

    internal static BuildingTempInfo Building(
        int templateId,
        int masterType,
        int next = 0,
        string pre = "",
        int playerGrades = 1,
        int gold = 0,
        int crystals = 0,
        int time = 0,
        int property1 = 0,
        int property2 = 0,
        int unlocks = 0) =>
        new()
        {
            TemplateId = templateId,
            MasterType = masterType,
            SonType = templateId / 100,
            BuildingGrade = templateId % 100,
            PreTemplateId = pre,
            NextGradeTemplateId = next,
            NextTemplateId = unlocks,
            PlayerGrades = playerGrades,
            GoldConsume = gold,
            CrystalsConsume = crystals,
            UpgradeTime = time,
            Property1 = property1,
            Property2 = property2,
        };
}
