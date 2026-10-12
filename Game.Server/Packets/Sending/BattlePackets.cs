using System.Globalization;
using com.road.yishi.proto.battle;
using com.road.yishi.proto.chat;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public sealed class BattlePackets(ArmyPackets armyPackets, TemplateCatalog templates, GameRules rules, ServerSettings settings)
{
    private const int PlayerSide = 1;
    private const int PlayerHeroType = 1;
    private const int AttackModel = 2;
    private const int StartCountDown = 60000;
    private const int VictoryResult = 1;
    private const int CampaignBattleScene = 3;
    private const int SystemChatChannel = 3;
    private const int StoppedByUser = 1;
    private const int SkillAccepted = 0;
    private const int SkillRefused = 1;
    private const string AttackMillisFormat = "yyyy-MM-dd HH:mm:ss";

    public BattlePrepareMsg Prepare(GamePlayer player, PlayerBattle.Fight fight)
    {
        var setup = fight.Setup;
        var hero = armyPackets.Hero(player);
        var skills = hero.SkillScript.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();

        var prepare = new BattlePrepareMsg
        {
            BattleId = fight.BattleId,
            BattleType = setup.BattleType,
            MapTempId = setup.MapTempId != 0 ? setup.MapTempId : fight.MapId,
            NeedAnimation = true,
            Side = PlayerSide,
            UseWay = 0,
            AttackModel = AttackModel,
            reinforceCount = 0,
            currentReinforce = 0,
            BattleCapity = 1,
            DamageImprove = 0,
        };

        var soldiers = ArmySoldiers(player, setup).ToList();

        soldiers.AddRange((setup.Soldiers ?? []).Select(soldier => new SoldierMsg
        {
            LivingId = soldier.LivingId,
            TempId = soldier.TempId,
            Type = soldier.Type,
            Side = soldier.Side,
            Pos = soldier.Pos,
            InitHp = soldier.Hp,
            Hp = soldier.Hp,
            QteTime = 0,
            CastTime = soldier.CastTime,
            SkillIds = [.. soldier.SkillIds],
        }));

        prepare.Soldiers.AddRange(soldiers.OrderBy(soldier => soldier.Side).ThenBy(soldier => soldier.LivingId));

        var heroes = new List<HeroMsg>
        {
            Hero(
                player.PlayerId,
                setup.PlayerLivingId,
                player.PlayerId,
                player.Profile.Pic,
                player.Profile.Pic,
                PlayerHeroType,
                player.Profile.NickName,
                player.Profile.Grades,
                PlayerSide,
                setup.PlayerPos,
                hero.TotalLive,
                setup.PlayerSp ?? player.Battle.HeroSp,
                templates.Get<GameHeroTempInfo>(player.Profile.Pic).Captain,
                "",
                setup.PlayerCastTime,
                skills,
                settings.ServerName,
                player.Pawns.InArmy.FirstOrDefault()?.TemplateId ?? 0),
        };

        heroes.AddRange((setup.Heroes ?? []).Select(npc => Hero(
            npc.HeroId,
            npc.LivingId,
            0,
            0,
            npc.TempId,
            npc.Type,
            npc.NickName,
            npc.Grade,
            npc.Side,
            npc.Pos,
            npc.Hp,
            0,
            npc.Captain,
            npc.Res,
            npc.CastTime,
            [.. npc.SkillIds],
            "")));

        prepare.Heros.AddRange(heroes.OrderBy(hero => hero.Side).ThenBy(hero => hero.LivingId));

        prepare.CoolDowns.AddRange(skills.Reverse().Select(skill => new CoolDownMsg { TemplatedId = skill, CoolDown = 0, CoolType = 1, AppearCoolDown = 0 }));

        return prepare;
    }

    private IEnumerable<SoldierMsg> ArmySoldiers(GamePlayer player, CampaignScripts.ScriptAction setup)
    {
        var livingIds = setup.ArmyLivingIds ?? [];
        var positions = setup.ArmyPositions ?? [];

        if (livingIds.Count == 0 || player.Pawns.InArmy.FirstOrDefault() is not { } troop)
        {
            yield break;
        }

        var pawn = templates.Get<PawnTempInfo>(troop.TemplateId);
        var totalHp = (int)((long)armyPackets.SoldierLive(player, pawn) * troop.InArmy / 100);

        for (var group = 0; group < livingIds.Count; group++)
        {
            var hp = totalHp / livingIds.Count + (group < totalHp % livingIds.Count ? 1 : 0);

            yield return new SoldierMsg
            {
                LivingId = livingIds[group],
                TempId = pawn.TemplateId,
                Type = 1,
                Side = PlayerSide,
                Pos = positions[group],
                InitHp = hp,
                Hp = hp,
                QteTime = 0,
                CastTime = setup.ArmyCastTime,
                SkillIds = [.. setup.ArmySkillIds ?? []],
            };
        }
    }

    public static BattleStartMsg Start(PlayerBattle.Fight fight) => new()
    {
        Frame = 0,
        mainType = fight.Setup.BattleType,
        CountDown = StartCountDown,
    };

    public static AttackOrderMsg Order(PlayerBattle.Fight fight, CampaignScripts.BattleOrder order, DateTime executesAt)
    {
        var attack = new AttackOrderMsg
        {
            BattleId = fight.BattleId,
            Frame = order.Frame,
            OrderId = order.OrderId,
            IsPassive = order.IsPassive,
            LivingId = order.LivingId,
            Sp = order.Sp,
            SpAdded = order.SpAdded,
            ExecFrame = order.Frame,
            FrameNum = order.FrameNum,
            AttackMillis = executesAt.ToString(AttackMillisFormat, CultureInfo.InvariantCulture),
            Awake = 0,
        };

        attack.Damages.AddRange(order.Damages.Select(damage => new DamageMsg
        {
            LivingId = damage.LivingId,
            DamageType = damage.DamageType,
            HasIcon = false,
            DamageValue = damage.DamageValue,
            LeftValue = damage.LeftValue,
            ExtraData = damage.ExtraData,
            Parry = damage.Parry,
            Order = damage.Order,
            HpLimit = 0,
            ResistValue = 0,
            ResistType = 0,
        }));

        attack.Buffers.AddRange((order.Buffers ?? []).Select(buffer => new BufferMsg
        {
            BufferId = buffer.BufferId,
            TemplateId = buffer.TemplateId,
            SourceId = buffer.SourceId,
            TargetId = buffer.TargetId,
            CurTurn = buffer.CurTurn,
            ExecFrame = buffer.ExecFrame,
            SeeType = buffer.SeeType,
            ExeWay = buffer.ExeWay,
            PressedNum = buffer.PressedNum,
            MaxTurn = buffer.MaxTurn,
        }));

        return attack;
    }

    public static UserStopMsg Stopped() => new() { Type = StoppedByUser, Order = 0 };

    public static HeroOrderMsg SkillOrdered(PlayerBattle.Fight fight, int livingId, int skillId, CampaignScripts.BattleOrder? order)
    {
        var ordered = new HeroOrderMsg
        {
            BattleId = fight.BattleId,
            HeroIndexId = livingId,
            SkillId = skillId,
            Result = order is null ? SkillRefused : SkillAccepted,
            CastTime = 0,
            QteTime = 0,
        };

        if (order is not null)
        {
            ordered.TargetIndexs = [.. order.Damages.Select(damage => damage.LivingId)];
        }

        return ordered;
    }

    public static PrepareOverMsg Over(PlayerBattle.Fight fight)
    {
        var over = new PrepareOverMsg { Frame = fight.Setup.OverFrame };

        over.PrepareOverLivings.AddRange((fight.Setup.OverLivings ?? [])
            .Select(living => new PrepareOverLivingMsg { CalcType = living.CalcType, LivingId = living.LivingId, Sp = living.Sp }));

        return over;
    }

    public static BattleReportMsg Victory(PlayerBattle.Fight fight, int gpBonus) => new()
    {
        BattleResult = VictoryResult,
        StrategyBonus = 0,
        GpBonus = gpBonus,
        BattleScene = fight.Setup.BattleScene != 0 ? fight.Setup.BattleScene : CampaignBattleScene,
        FailCount = 0,
        GoldBonus = 0,
        PetGpBonus = 0,
    };

    public ChatChannelMsg ExperienceGained(int experience) => new()
    {
        Channel = SystemChatChannel,
        EncodeMsg = string.Format(CultureInfo.InvariantCulture, rules.Experience.GainedMessage.Value, experience.ToString("#,0", CultureInfo.InvariantCulture)),
    };

    private static HeroMsg Hero(
        int heroId,
        int livingId,
        int userId,
        int userPics,
        int tempId,
        int type,
        string nickName,
        int grade,
        int side,
        int pos,
        int hp,
        int sp,
        int captain,
        string res,
        int castTime,
        int[] skills,
        string serverName,
        int pawnTempId = 0) => new()
    {
        HeroId = heroId,
        LivingId = livingId,
        UserId = userId,
        UserPics = userPics,
        TempId = tempId,
        Type = type,
        NickName = nickName,
        Grade = grade,
        Side = side,
        Pos = pos,
        MaxHp = hp,
        InitHp = hp,
        Hp = hp,
        Hp2 = 0,
        Sp = sp,
        SlotAvata = "",
        ClothAvate = "",
        CloakPath = "",
        HairPath = "",
        Captain = captain,
        Res = res,
        QteTime = 0,
        CastTime = castTime,
        PawnTempId = pawnTempId,
        SkillIds = skills,
        HeadId = 0,
        IsShow = false,
        ServerName = serverName,
        WingAvata = "",
        FashionArmAvata = "",
        FashionClothAvata = "",
        Awake = 0,
        LivingId2 = 0,
        fateskillTempIds = "",
        IsChange = false,
        HasShadow = false,
    };
}
