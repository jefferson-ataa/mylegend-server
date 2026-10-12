using com.road.yishi.proto.army;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public sealed class ArmyPackets(TemplateCatalog templates, GameRules rules)
{
    private const int CastleFightPos = 3;
    private const int WeaponSlot = 0;
    private const int ClothSlot = 2;
    private const int LiveIndex = 4;

    public ArmyMsg Serial(GamePlayer player)
    {
        var profile = player.Profile;
        var castle = player.Castle;
        var hero = rules.Hero;

        var army = new ArmyMsg
        {
            ArmyId = player.PlayerId,
            PlayerId = player.PlayerId,
            NickName = profile.NickName,
            MapId = castle.MapId,
            CurPosX = OuterCityPosition(player).PosX,
            CurPosY = OuterCityPosition(player).PosY,
            State = 0,
            Type = hero.ArmyType.Value,
            SimpleHeroInfo = Hero(player),
            ConsortiaId = 0,
            ConsortiaName = "",
            fightingCapacity = 0,
            gpOrder = 0,
            Grades = profile.Grades,
            Arm = Avatar(player, WeaponSlot),
            Cloth = Avatar(player, ClothSlot),
            mounttempId = 0,
            Wing = "",
            Hat = "",
            FashionArm = "",
            FashionCloth = "",
            Hide = false,
            pettempId = 0,
            PetQuqlity = 0,
            PetName = "",
        };

        army.ArmyPawns.AddRange(ArmyPawns(player));

        return army;
    }

    public (int PosX, int PosY) OuterCityPosition(GamePlayer player) =>
        player.OuterCityArmy.Position ?? (player.Castle.PosX + rules.Hero.ArmyHomeOffsetX.Value, player.Castle.PosY + rules.Hero.ArmyHomeOffsetY.Value);

    public MapUpdatedMsg Updated(GamePlayer player, int state)
    {
        var profile = player.Profile;
        var castle = player.Castle;
        var hero = rules.Hero;

        return new MapUpdatedMsg
        {
            UpdatedType = (int)MapUpdateType.Army,
            Army = new ArmyMsg
            {
                ArmyId = player.PlayerId,
                PlayerId = player.PlayerId,
                NickName = profile.NickName,
                MapId = castle.MapId,
                CurPosX = OuterCityPosition(player).PosX,
                CurPosY = OuterCityPosition(player).PosY,
                State = state,
                Type = hero.ArmyType.Value,
                ConsortiaId = 0,
                ConsortiaName = "",
                fightingCapacity = 0,
                gpOrder = 0,
                Grades = profile.Grades,
                Arm = Avatar(player, WeaponSlot),
                Cloth = Avatar(player, ClothSlot),
                Job = templates.Get<GameHeroTempInfo>(profile.Pic).Job,
                ChangeSharp = 0,
                herotempId = profile.Pic,
                Geste = 0,
                IsVip = false,
                VipType = 0,
                mounttempId = 0,
                MountGrade = 0,
                Wing = "",
                Hat = "",
                FashionArm = "",
                FashionCloth = "",
                Hide = false,
                Appellid = 0,
                FateSkills = "",
                pettempId = 0,
                PetQuqlity = 0,
                PetName = "",
            },
        };
    }

    public static ArmyMsg CampaignPosition(GamePlayer player, int state) => new()
    {
        ArmyId = player.PlayerId,
        PlayerId = player.PlayerId,
        CurPosX = player.Campaign.PosX,
        CurPosY = player.Campaign.PosY,
        State = state,
    };

    public ArmyPawnUpdatedMsg CastlePawns(GamePlayer player)
    {
        var pawns = new ArmyPawnUpdatedMsg();

        pawns.ArmyPawns.AddRange(templates.All<PawnTempInfo>()
            .Where(pawn => pawn.Level == 1 && player.Buildings.Has(pawn.NeedBuilding / 100, pawn.NeedBuilding % 100))
            .OrderBy(pawn => pawn.SonType)
            .Select(pawn => CastlePawn(player, pawn, player.Pawns.Find(pawn.SonType)?.OwnPawns ?? 0)));

        return pawns;
    }

    public SimpleHeroInfoMsg Hero(GamePlayer player)
    {
        var profile = player.Profile;
        var template = templates.Get<GameHeroTempInfo>(profile.Pic);
        var hero = rules.Hero;
        var growth = hero.GrowthByJob.Value.FirstOrDefault(row => row.Job == template.Job) ?? new GameRules.HeroGrowth(template.Job, 0, 0, 0, 0, 0);
        var levels = Math.Max(0, profile.Grades - 1);

        var bonus = EquipmentBonus(player);
        var effects = TechnologyEffects(player);
        bonus.AddDirect(
            Effect(effects, EffectPropertyType.HeroAttack, EffectPropertyType.AdvancedHeroAttack),
            Effect(effects, EffectPropertyType.HeroDefence, EffectPropertyType.AdvancedHeroDefence),
            Effect(effects, EffectPropertyType.HeroMagicAttack, EffectPropertyType.AdvancedHeroMagicAttack),
            Effect(effects, EffectPropertyType.HeroMagicDefence, EffectPropertyType.AdvancedHeroMagicDefence),
            0,
            0,
            Effect(effects, EffectPropertyType.HeroLive, EffectPropertyType.AdvancedHeroLive),
            Effect(effects, EffectPropertyType.HeroConat, EffectPropertyType.AdvancedHeroConat));

        var power = template.Power + levels * growth.Power;
        var agility = template.Agility + levels * growth.Agility;
        var intellect = template.Intellect + levels * growth.Intellect;
        var physique = template.Physique + levels * growth.Physique;
        var captain = template.Captain + levels * growth.Captain;
        var totalPower = power + bonus.Power;
        var totalAgility = agility + bonus.Agility;
        var totalIntellect = intellect + bonus.Intellect;
        var totalPhysique = physique + bonus.Physique;
        var totalCaptain = captain + bonus.Captain;
        var phyAttack = template.Attack + totalPower * hero.AttackPerPower.Value;
        var phyDefence = template.Defence + totalPower * hero.DefencePerPower.Value + totalAgility * hero.DefencePerAgility.Value;
        var magicAttack = template.MagicAttack + totalIntellect * hero.MagicAttackPerIntellect.Value;
        var magicDefence = template.MagicDefence + totalAgility * hero.MagicDefencePerAgility.Value + totalIntellect * hero.MagicDefencePerIntellect.Value;
        var live = template.Live + totalPhysique * hero.LivePerPhysique.Value + profile.Grades * hero.LivePerGrade.Value;
        var skills = template.SkillScript.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return new SimpleHeroInfoMsg
        {
            HeroId = player.PlayerId,
            NickName = profile.NickName,
            TempateId = profile.Pic,
            PlayerId = player.PlayerId,
            RemainPoint = 0,
            SkillPoint = 0,
            SkillScript = string.Concat(skills.Select(skill => skill + ",")),
            FastKey = profile.FastKey != "" ? profile.FastKey : string.Concat(skills.Select(skill => (int.TryParse(skill, out var id) ? id / 100 : 0) + ",")),
            Hp = live + bonus.Live,
            Blood = 0,
            BloodId = 0,
            TotalPower = totalPower,
            TotalAgility = totalAgility,
            TotalIntellect = totalIntellect,
            TotalCaptain = totalCaptain,
            TotalPhysique = totalPhysique,
            TotalPhyAttack = phyAttack + bonus.Attack,
            TotalPhyDefence = phyDefence + bonus.Defence,
            TotalMagicAttack = magicAttack + bonus.MagicAttack,
            TotalMagicDefence = magicDefence + bonus.MagicDefence,
            TotalForceHit = template.ForceHit + bonus.ForceHit,
            TotalParry = template.Parry + bonus.Parry,
            TotalConatArmy = totalCaptain + bonus.Conat,
            TotalLive = live + bonus.Live,
            BasePower = power,
            BaseAgility = agility,
            BaseIntellect = intellect,
            BaseCaptain = captain,
            BasePhysique = physique,
            BasePhyAttack = phyAttack,
            BasePhyDefence = phyDefence,
            BaseMagicAttack = magicAttack,
            BaseMagicDefence = magicDefence,
            BaseForceHit = template.ForceHit,
            BaseParry = template.Parry,
            BaseConatArmy = totalCaptain,
            BaseLive = live,
            PowerPoint = 0,
            AgilityPoint = 0,
            IntellectPoint = 0,
            CaptainPoint = 0,
            PhysiquePoint = 0,
            FightPos = 1,
            SkillIndex = 0,
            isactiveSecond = false,
            HeadId = 0,
            TotalStrength = 0,
            BaseStrength = 0,
            TotalTenacity = 0,
            BaseTenacity = 0,
        };
    }

    public string Arm(GamePlayer player) => Avatar(player, WeaponSlot);

    public string Cloth(GamePlayer player) => Avatar(player, ClothSlot);

    public string Avatar(GamePlayer player, int slot) =>
        Equipment(player).FirstOrDefault(item => item.Pos == slot) is { } item ? templates.Get<ItemTempInfo>(item.TemplateId).Avata : "";

    public IEnumerable<ArmyPawnInfoMsg> ArmyPawns(GamePlayer player) =>
        player.Pawns.InArmy.Select(pawn => CastlePawn(player, templates.Get<PawnTempInfo>(pawn.TemplateId), pawn.InArmy, player.PlayerId));

    public IReadOnlyDictionary<int, int> TechnologyEffects(GamePlayer player)
    {
        var effects = new Dictionary<int, int>();

        foreach (var building in player.Buildings.All)
        {
            if (templates.Find<BuildingTempInfo>(building.TemplateId) is not { BuildingGrade: > 0 } template
                || (BuildingMasterType)template.MasterType is not (BuildingMasterType.InternalTechnology or BuildingMasterType.MilitaryTechnology)
                || templates.Find<EffectTempInfo>(template.Property1) is not { } effect)
            {
                continue;
            }

            effects[effect.PropertyType1] = effects.GetValueOrDefault(effect.PropertyType1) + effect.Property1 * template.BuildingGrade;
        }

        return effects;
    }

    public (int[] Data, int[] Percent) SoldierBonus(GamePlayer player)
    {
        var effects = TechnologyEffects(player);
        int[] bonus =
        [
            Effect(effects, EffectPropertyType.SoldierAttack, EffectPropertyType.AdvancedSoldierAttack),
            Effect(effects, EffectPropertyType.SoldierDefence, EffectPropertyType.AdvancedSoldierDefence),
            Effect(effects, EffectPropertyType.SoldierMagicAttack, EffectPropertyType.AdvancedSoldierMagicAttack),
            Effect(effects, EffectPropertyType.SoldierMagicDefence, EffectPropertyType.AdvancedSoldierMagicDefence),
            Effect(effects, EffectPropertyType.SoldierLive, EffectPropertyType.AdvancedSoldierLive),
        ];
        var none = new int[bonus.Length];

        return rules.Technology.SoldierEffectsArePercent.Value ? (none, bonus) : (bonus, none);
    }

    public int SoldierLive(GamePlayer player, PawnTempInfo pawn)
    {
        var (data, percent) = SoldierBonus(player);

        return (int)((long)(pawn.Live + data[LiveIndex]) * (100 + percent[LiveIndex]) / 100);
    }

    public ArmyPawnInfoMsg CastlePawn(GamePlayer player, PawnTempInfo pawn, int ownPawns, int armyId = 0)
    {
        var (data, percent) = SoldierBonus(player);

        return CastlePawn(pawn, ownPawns, armyId, data, percent);
    }

    private static int Effect(IReadOnlyDictionary<int, int> effects, EffectPropertyType basic, EffectPropertyType advanced) =>
        effects.GetValueOrDefault((int)basic) + effects.GetValueOrDefault((int)advanced);

    public static ArmyPawnInfoMsg CastlePawn(PawnTempInfo pawn, int ownPawns, int armyId = 0, int[]? effectData = null, int[]? effectPercent = null)
    {
        var info = new ArmyPawnInfoMsg
        {
            ArmyId = armyId,
            Sites = 0,
            SonType = pawn.SonType,
            TempateId = pawn.TemplateId,
            OwnPawns = ownPawns,
            FightPos = CastleFightPos,
            specialtempIds = "",
            BlessNum = 0,
        };

        info.PawnLives.AddRange(new[] { pawn.Attack, pawn.Defence, pawn.MagicAttack, pawn.MagicDefence, pawn.Live, pawn.ForceHit, pawn.Parry }
            .Select((value, index) => new PropertyMsg
            {
                TempData = value,
                effectPer = effectPercent is not null && index < effectPercent.Length ? effectPercent[index] : 0,
                effectData = effectData is not null && index < effectData.Length ? effectData[index] : 0,
                bagPer = 0,
                bagData = 0,
                starPer = 0,
                starData = 0,
                powcardPer = 0,
                powcardData = 0,
                skillPer = 0,
                skillData = 0,
                baseJoin = 0,
            }));

        return info;
    }

    private static IEnumerable<PlayerItems.Item> Equipment(GamePlayer player) =>
        player.Items.All.Where(item => item.BagType == (int)BagType.HeroEquipment && item.ObjectId == player.PlayerId);

    private Bonus EquipmentBonus(GamePlayer player)
    {
        var bonus = new Bonus();

        foreach (var item in Equipment(player))
        {
            var template = templates.Get<ItemTempInfo>(item.TemplateId);
            bonus.AddPrimary(template.Power, template.Agility, template.Intellect, template.Captain, template.Physique);
            bonus.AddDirect(template.Attack, template.Defence, template.MagicAttack, template.MagicDefence, template.ForceHit, template.Parry, template.Live, template.Conat);

            if (item.RandomSkill1 != 0 && templates.Find<SkillPropertyTempInfo>(item.RandomSkill1) is { AddType: true } skill)
            {
                bonus.AddPrimary(skill.Power, skill.Agility, skill.Intellect, skill.Captain, skill.Physique);
                bonus.AddDirect(skill.Attack, skill.Defence, skill.MagicAttack, skill.MagicDefence, skill.ForceHit, skill.Parry, skill.Live, skill.Conat);
            }
        }

        return bonus;
    }

    private sealed class Bonus
    {
        public int Power { get; private set; }

        public int Agility { get; private set; }

        public int Intellect { get; private set; }

        public int Captain { get; private set; }

        public int Physique { get; private set; }

        public int Attack { get; private set; }

        public int Defence { get; private set; }

        public int MagicAttack { get; private set; }

        public int MagicDefence { get; private set; }

        public int ForceHit { get; private set; }

        public int Parry { get; private set; }

        public int Live { get; private set; }

        public int Conat { get; private set; }

        public void AddPrimary(int power, int agility, int intellect, int captain, int physique)
        {
            Power += power;
            Agility += agility;
            Intellect += intellect;
            Captain += captain;
            Physique += physique;
        }

        public void AddDirect(int attack, int defence, int magicAttack, int magicDefence, int forceHit, int parry, int live, int conat)
        {
            Attack += attack;
            Defence += defence;
            MagicAttack += magicAttack;
            MagicDefence += magicDefence;
            ForceHit += forceHit;
            Parry += parry;
            Live += live;
            Conat += conat;
        }
    }
}
