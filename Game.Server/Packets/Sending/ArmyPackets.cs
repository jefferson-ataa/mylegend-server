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
            Arm = "",
            Cloth = "",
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
                Arm = "",
                Cloth = "",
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
            .Select(pawn => CastlePawn(pawn, player.Pawns.Find(pawn.SonType)?.OwnPawns ?? 0)));

        return pawns;
    }

    public SimpleHeroInfoMsg Hero(GamePlayer player)
    {
        var profile = player.Profile;
        var template = templates.Get<GameHeroTempInfo>(profile.Pic);
        var hero = rules.Hero;
        var growth = hero.GrowthByJob.Value.FirstOrDefault(row => row.Job == template.Job) ?? new GameRules.HeroGrowth(template.Job, 0, 0, 0, 0, 0);
        var levels = Math.Max(0, profile.Grades - 1);

        var power = template.Power + levels * growth.Power;
        var agility = template.Agility + levels * growth.Agility;
        var intellect = template.Intellect + levels * growth.Intellect;
        var physique = template.Physique + levels * growth.Physique;
        var captain = template.Captain + levels * growth.Captain;
        var phyAttack = template.Attack + power * hero.AttackPerPower.Value;
        var phyDefence = template.Defence + power * hero.DefencePerPower.Value + agility * hero.DefencePerAgility.Value;
        var magicAttack = template.MagicAttack + intellect * hero.MagicAttackPerIntellect.Value;
        var magicDefence = template.MagicDefence + agility * hero.MagicDefencePerAgility.Value + intellect * hero.MagicDefencePerIntellect.Value;
        var live = template.Live + physique * hero.LivePerPhysique.Value + profile.Grades * hero.LivePerGrade.Value;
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
            Hp = live,
            Blood = 0,
            BloodId = 0,
            TotalPower = power,
            TotalAgility = agility,
            TotalIntellect = intellect,
            TotalCaptain = captain,
            TotalPhysique = physique,
            TotalPhyAttack = phyAttack,
            TotalPhyDefence = phyDefence,
            TotalMagicAttack = magicAttack,
            TotalMagicDefence = magicDefence,
            TotalForceHit = template.ForceHit,
            TotalParry = template.Parry,
            TotalConatArmy = captain,
            TotalLive = live,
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
            BaseConatArmy = captain,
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

    public IEnumerable<ArmyPawnInfoMsg> ArmyPawns(GamePlayer player) =>
        player.Pawns.InArmy.Select(pawn => CastlePawn(templates.Get<PawnTempInfo>(pawn.TemplateId), pawn.InArmy, player.PlayerId));

    public static ArmyPawnInfoMsg CastlePawn(PawnTempInfo pawn, int ownPawns, int armyId = 0)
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
            .Select(value => new PropertyMsg
            {
                TempData = value,
                effectPer = 0,
                effectData = 0,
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
}
