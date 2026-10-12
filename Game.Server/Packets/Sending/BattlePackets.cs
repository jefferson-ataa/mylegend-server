using com.road.yishi.proto.battle;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;

namespace Game.Server.Packets.Sending;

public sealed class BattlePackets(ArmyPackets armyPackets, TemplateCatalog templates, ServerSettings settings)
{
    private const int PlayerSide = 1;
    private const int PlayerHeroType = 1;
    private const int AttackModel = 2;
    private const int StartCountDown = 60000;

    public BattlePrepareMsg Prepare(GamePlayer player, PlayerBattle.Fight fight)
    {
        var setup = fight.Setup;
        var hero = armyPackets.Hero(player);
        var skills = hero.SkillScript.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();

        var prepare = new BattlePrepareMsg
        {
            BattleId = fight.BattleId,
            BattleType = setup.BattleType,
            MapTempId = fight.MapId,
            NeedAnimation = true,
            Side = PlayerSide,
            UseWay = 0,
            AttackModel = AttackModel,
            reinforceCount = 0,
            currentReinforce = 0,
            BattleCapity = 1,
            DamageImprove = 0,
        };

        prepare.Soldiers.AddRange((setup.Soldiers ?? []).Select(soldier => new SoldierMsg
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

        prepare.Heros.Add(Hero(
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
            player.Battle.HeroSp,
            templates.Get<GameHeroTempInfo>(player.Profile.Pic).Captain,
            "",
            setup.PlayerCastTime,
            skills,
            settings.ServerName));

        prepare.Heros.AddRange((setup.Heroes ?? []).Select(npc => Hero(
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

        prepare.CoolDowns.AddRange(skills.Reverse().Select(skill => new CoolDownMsg { TemplatedId = skill, CoolDown = 0, CoolType = 1, AppearCoolDown = 0 }));

        return prepare;
    }

    public static BattleStartMsg Start(PlayerBattle.Fight fight) => new()
    {
        Frame = 0,
        mainType = fight.Setup.BattleType,
        CountDown = StartCountDown,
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
        string serverName) => new()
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
        PawnTempId = 0,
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
