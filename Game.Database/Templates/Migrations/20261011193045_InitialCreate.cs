using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Game.Database.Templates.Migrations
{
    public partial class InitialCreate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActionInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    ActionId = table.Column<int>(type: "int", nullable: false),
                    ActionType = table.Column<int>(type: "int", nullable: false),
                    Frame = table.Column<int>(type: "int", nullable: false),
                    Para = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Sex = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActionInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "ActionTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    ActionId = table.Column<int>(type: "int", nullable: false),
                    ActionName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AttackTimes = table.Column<int>(type: "int", nullable: false),
                    FrameNum = table.Column<int>(type: "int", nullable: false),
                    AttackType = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActionTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "ActiveTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Sort = table.Column<int>(type: "int", nullable: false),
                    ActiveName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ActiveTime = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MaxCount = table.Column<int>(type: "int", nullable: false),
                    Levels = table.Column<int>(type: "int", nullable: false),
                    Gold = table.Column<int>(type: "int", nullable: false),
                    Exp = table.Column<int>(type: "int", nullable: false),
                    Strategy = table.Column<int>(type: "int", nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    DropList = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActiveTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "AppellInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Descript = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Quality = table.Column<int>(type: "int", nullable: false),
                    Notice = table.Column<bool>(type: "bit", nullable: false),
                    Perfix = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Sort = table.Column<int>(type: "int", nullable: false),
                    IsLong = table.Column<bool>(type: "bit", nullable: false),
                    CondtionType = table.Column<int>(type: "int", nullable: false),
                    Para = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Job = table.Column<int>(type: "int", nullable: false),
                    ShowParam = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Skills = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Buffs = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Time = table.Column<int>(type: "int", nullable: false),
                    IsHide = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppellInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "BottleItem",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BottleItem", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "BuildingTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Camp = table.Column<int>(type: "int", nullable: false),
                    BuildingName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    BuildingGrade = table.Column<int>(type: "int", nullable: false),
                    PreTemplateId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NextGradeTemplateId = table.Column<int>(type: "int", nullable: false),
                    NextTemplateId = table.Column<int>(type: "int", nullable: false),
                    PlayerGrades = table.Column<int>(type: "int", nullable: false),
                    CrystalsConsume = table.Column<int>(type: "int", nullable: false),
                    GoldConsume = table.Column<int>(type: "int", nullable: false),
                    Reputation = table.Column<int>(type: "int", nullable: false),
                    UpgradeTime = table.Column<int>(type: "int", nullable: false),
                    Property1 = table.Column<int>(type: "int", nullable: false),
                    Property2 = table.Column<int>(type: "int", nullable: false),
                    Property3 = table.Column<int>(type: "int", nullable: false),
                    Property4 = table.Column<int>(type: "int", nullable: false),
                    Property5 = table.Column<int>(type: "int", nullable: false),
                    Property6 = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Activity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PosX = table.Column<int>(type: "int", nullable: false),
                    PosY = table.Column<int>(type: "int", nullable: false),
                    TitleX = table.Column<int>(type: "int", nullable: false),
                    TitleY = table.Column<int>(type: "int", nullable: false),
                    PicPath = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BuildingTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "CampaignBufferTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Types = table.Column<int>(type: "int", nullable: false),
                    Grades = table.Column<int>(type: "int", nullable: false),
                    Attack = table.Column<int>(type: "int", nullable: false),
                    Defence = table.Column<int>(type: "int", nullable: false),
                    MagicAttack = table.Column<int>(type: "int", nullable: false),
                    MagicDefence = table.Column<int>(type: "int", nullable: false),
                    Leadpawn = table.Column<int>(type: "int", nullable: false),
                    Live = table.Column<int>(type: "int", nullable: false),
                    Crit = table.Column<int>(type: "int", nullable: false),
                    Block = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignBufferTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "CampaignDataInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    NodeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    Property1 = table.Column<int>(type: "int", nullable: false),
                    Property2 = table.Column<int>(type: "int", nullable: false),
                    Property3 = table.Column<int>(type: "int", nullable: false),
                    Property4 = table.Column<int>(type: "int", nullable: false),
                    HeroGP = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    BattleType = table.Column<int>(type: "int", nullable: false),
                    StyleType = table.Column<int>(type: "int", nullable: false),
                    Formation = table.Column<int>(type: "int", nullable: false),
                    PatrolPos = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AttackTypes = table.Column<int>(type: "int", nullable: false),
                    NameColor = table.Column<int>(type: "int", nullable: false),
                    SizeType = table.Column<int>(type: "int", nullable: false),
                    Param1 = table.Column<int>(type: "int", nullable: false),
                    Param2 = table.Column<int>(type: "int", nullable: false),
                    Param3 = table.Column<int>(type: "int", nullable: false),
                    Param4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Param5 = table.Column<int>(type: "int", nullable: false),
                    Param6 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HeroIds = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignDataInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "CampaignInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    CampaignName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Types = table.Column<int>(type: "int", nullable: false),
                    SonTypes = table.Column<int>(type: "int", nullable: false),
                    LandId = table.Column<int>(type: "int", nullable: false),
                    DungeonId = table.Column<int>(type: "int", nullable: false),
                    AreaId = table.Column<int>(type: "int", nullable: false),
                    MinLevel = table.Column<int>(type: "int", nullable: false),
                    MaxLevel = table.Column<int>(type: "int", nullable: false),
                    PreCampaignId = table.Column<int>(type: "int", nullable: false),
                    NextCampaignId = table.Column<int>(type: "int", nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    DifficultyGrade = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    CardPayment = table.Column<int>(type: "int", nullable: false),
                    PosX = table.Column<int>(type: "int", nullable: false),
                    PosY = table.Column<int>(type: "int", nullable: false),
                    Item = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    StandSecond = table.Column<int>(type: "int", nullable: false),
                    StandardDamage = table.Column<int>(type: "int", nullable: false),
                    StandardHurt = table.Column<int>(type: "int", nullable: false),
                    BaseGp = table.Column<int>(type: "int", nullable: false),
                    OpenTime = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StopTime = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "ComposeTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false),
                    Types = table.Column<int>(type: "int", nullable: false),
                    Material1 = table.Column<int>(type: "int", nullable: false),
                    Count1 = table.Column<int>(type: "int", nullable: false),
                    Material2 = table.Column<int>(type: "int", nullable: false),
                    Count2 = table.Column<int>(type: "int", nullable: false),
                    Material3 = table.Column<int>(type: "int", nullable: false),
                    Count3 = table.Column<int>(type: "int", nullable: false),
                    Material4 = table.Column<int>(type: "int", nullable: false),
                    Count4 = table.Column<int>(type: "int", nullable: false),
                    NeedMinLevel = table.Column<int>(type: "int", nullable: false),
                    NeedBuildingTemp = table.Column<int>(type: "int", nullable: false),
                    NewMaterial = table.Column<int>(type: "int", nullable: false),
                    Counts = table.Column<int>(type: "int", nullable: false),
                    NeedGold = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComposeTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "ConfigInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    ConfigName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ConfigValue = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfigInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "ConsortiaLevelInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Types = table.Column<int>(type: "int", nullable: false),
                    Levels = table.Column<int>(type: "int", nullable: false),
                    LevelName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PreTemplateId = table.Column<int>(type: "int", nullable: false),
                    NextTemplateId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NeedOffer = table.Column<int>(type: "int", nullable: false),
                    CodeTime = table.Column<int>(type: "int", nullable: false),
                    Property1 = table.Column<int>(type: "int", nullable: false),
                    Property2 = table.Column<int>(type: "int", nullable: false),
                    Property3 = table.Column<int>(type: "int", nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsortiaLevelInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "DistrictDropInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    District = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false),
                    ValidDate = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DistrictDropInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "DropViewInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    CondictionType = table.Column<int>(type: "int", nullable: false),
                    Site = table.Column<int>(type: "int", nullable: false),
                    Names = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Res = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DropViewInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "EffectTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Camp = table.Column<int>(type: "int", nullable: false),
                    EffectName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OwnTypes = table.Column<int>(type: "int", nullable: false),
                    MaxGrade = table.Column<int>(type: "int", nullable: false),
                    PlayerGrade = table.Column<int>(type: "int", nullable: false),
                    PreBuildingtemplateId = table.Column<int>(type: "int", nullable: false),
                    PreTemplateId = table.Column<int>(type: "int", nullable: false),
                    UseType = table.Column<int>(type: "int", nullable: false),
                    PropertyType1 = table.Column<int>(type: "int", nullable: false),
                    Property1 = table.Column<int>(type: "int", nullable: false),
                    PropertyType2 = table.Column<int>(type: "int", nullable: false),
                    Property2 = table.Column<int>(type: "int", nullable: false),
                    PropertyType3 = table.Column<int>(type: "int", nullable: false),
                    Property3 = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EffectTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "FirstChageItem",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    job = table.Column<int>(type: "int", nullable: false),
                    itemid = table.Column<int>(type: "int", nullable: false),
                    counts = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FirstChageItem", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "FishTemplateInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    ChannelIds = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    GP = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Speed = table.Column<int>(type: "int", nullable: false),
                    Length = table.Column<int>(type: "int", nullable: false),
                    IsBlock = table.Column<int>(type: "int", nullable: false),
                    Path = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RewardId = table.Column<int>(type: "int", nullable: false),
                    RewardCount = table.Column<int>(type: "int", nullable: false),
                    RageId1 = table.Column<int>(type: "int", nullable: false),
                    RageCount1 = table.Column<int>(type: "int", nullable: false),
                    RageId2 = table.Column<int>(type: "int", nullable: false),
                    RageCount2 = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FishTemplateInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "GameHeroTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HeroType = table.Column<int>(type: "int", nullable: false),
                    Job = table.Column<int>(type: "int", nullable: false),
                    Sexs = table.Column<int>(type: "int", nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Grades = table.Column<int>(type: "int", nullable: false),
                    AI = table.Column<int>(type: "int", nullable: false),
                    DefaultSkill = table.Column<int>(type: "int", nullable: false),
                    Power = table.Column<int>(type: "int", nullable: false),
                    Agility = table.Column<int>(type: "int", nullable: false),
                    Intellect = table.Column<int>(type: "int", nullable: false),
                    Captain = table.Column<int>(type: "int", nullable: false),
                    Physique = table.Column<int>(type: "int", nullable: false),
                    Attack = table.Column<int>(type: "int", nullable: false),
                    Defence = table.Column<int>(type: "int", nullable: false),
                    MagicAttack = table.Column<int>(type: "int", nullable: false),
                    MagicDefence = table.Column<int>(type: "int", nullable: false),
                    Live = table.Column<int>(type: "int", nullable: false),
                    Conat = table.Column<int>(type: "int", nullable: false),
                    ForceHit = table.Column<int>(type: "int", nullable: false),
                    Parry = table.Column<int>(type: "int", nullable: false),
                    SkillScript = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ResPath = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ArmPath = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ClothPath = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RejectType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AddName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FireResi = table.Column<int>(type: "int", nullable: false),
                    WaterResi = table.Column<int>(type: "int", nullable: false),
                    ElectResi = table.Column<int>(type: "int", nullable: false),
                    WindResi = table.Column<int>(type: "int", nullable: false),
                    DarkResi = table.Column<int>(type: "int", nullable: false),
                    LightResi = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameHeroTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "GradeDropInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    DropId = table.Column<int>(type: "int", nullable: false),
                    Grade = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<int>(type: "int", nullable: false),
                    Job = table.Column<int>(type: "int", nullable: false),
                    ValidDate = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradeDropInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "GuideValueTemp",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    MinLv = table.Column<int>(type: "int", nullable: false),
                    MaxLv = table.Column<int>(type: "int", nullable: false),
                    Parameter1 = table.Column<int>(type: "int", nullable: false),
                    Parameter2 = table.Column<int>(type: "int", nullable: false),
                    Parameter3 = table.Column<int>(type: "int", nullable: false),
                    Parameter4 = table.Column<int>(type: "int", nullable: false),
                    Parameter5 = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuideValueTemp", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "HeroAi",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    ID = table.Column<int>(type: "int", nullable: false),
                    Skills = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    CrazySkill = table.Column<int>(type: "int", nullable: false),
                    BottomSkill = table.Column<int>(type: "int", nullable: false),
                    BottomSkills = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    DeadSkill = table.Column<int>(type: "int", nullable: false),
                    LessHpSkill = table.Column<int>(type: "int", nullable: false),
                    AngrySkill = table.Column<int>(type: "int", nullable: false),
                    AwakenSkill = table.Column<int>(type: "int", nullable: false),
                    Soldiers = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HeroAi", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "ItemTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    Sexs = table.Column<int>(type: "int", nullable: false),
                    NeedGrades = table.Column<int>(type: "int", nullable: false),
                    MaxCount = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Job = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Power = table.Column<int>(type: "int", nullable: false),
                    Agility = table.Column<int>(type: "int", nullable: false),
                    Intellect = table.Column<int>(type: "int", nullable: false),
                    Captain = table.Column<int>(type: "int", nullable: false),
                    Attack = table.Column<int>(type: "int", nullable: false),
                    Defence = table.Column<int>(type: "int", nullable: false),
                    Physique = table.Column<int>(type: "int", nullable: false),
                    MagicAttack = table.Column<int>(type: "int", nullable: false),
                    MagicDefence = table.Column<int>(type: "int", nullable: false),
                    ForceHit = table.Column<int>(type: "int", nullable: false),
                    Parry = table.Column<int>(type: "int", nullable: false),
                    Live = table.Column<int>(type: "int", nullable: false),
                    Conat = table.Column<int>(type: "int", nullable: false),
                    Refresh = table.Column<int>(type: "int", nullable: false),
                    Property1 = table.Column<int>(type: "int", nullable: false),
                    Property2 = table.Column<int>(type: "int", nullable: false),
                    Property3 = table.Column<int>(type: "int", nullable: false),
                    Property4 = table.Column<int>(type: "int", nullable: false),
                    Property5 = table.Column<int>(type: "int", nullable: false),
                    Property6 = table.Column<int>(type: "int", nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Profile = table.Column<int>(type: "int", nullable: false),
                    SellGold = table.Column<int>(type: "int", nullable: false),
                    DefaultSkill = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Avata = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StrengthenMax = table.Column<int>(type: "int", nullable: false),
                    RandomSkillCount = table.Column<int>(type: "int", nullable: false),
                    SuiteId = table.Column<int>(type: "int", nullable: false),
                    StartingPrice = table.Column<int>(type: "int", nullable: false),
                    TransformId = table.Column<int>(type: "int", nullable: false),
                    IsCanBatch = table.Column<bool>(type: "bit", nullable: false),
                    Strength = table.Column<int>(type: "int", nullable: false),
                    Tenacity = table.Column<int>(type: "int", nullable: false),
                    ReduceResi = table.Column<int>(type: "int", nullable: false),
                    FireResi = table.Column<int>(type: "int", nullable: false),
                    WaterResi = table.Column<int>(type: "int", nullable: false),
                    ElectResi = table.Column<int>(type: "int", nullable: false),
                    WindResi = table.Column<int>(type: "int", nullable: false),
                    DarkResi = table.Column<int>(type: "int", nullable: false),
                    LightResi = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "KingContract",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Duration = table.Column<int>(type: "int", nullable: false),
                    NeedPoint = table.Column<int>(type: "int", nullable: false),
                    CanAdd = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KingContract", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "LeedDropInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    site = table.Column<int>(type: "int", nullable: false),
                    itemId = table.Column<int>(type: "int", nullable: false),
                    count = table.Column<int>(type: "int", nullable: false),
                    ValidDate = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeedDropInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "LeedTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PassCount = table.Column<int>(type: "int", nullable: false),
                    Num = table.Column<int>(type: "int", nullable: false),
                    Sort = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeedTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "MapInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    MapName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    MinLevel = table.Column<int>(type: "int", nullable: false),
                    MaxLevel = table.Column<int>(type: "int", nullable: false),
                    Width = table.Column<int>(type: "int", nullable: false),
                    Height = table.Column<int>(type: "int", nullable: false),
                    MapFileId = table.Column<int>(type: "int", nullable: false),
                    BattleGround = table.Column<int>(type: "int", nullable: false),
                    MusicPath = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Index = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MapInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "MapNodeInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false),
                    MapId = table.Column<int>(type: "int", nullable: false),
                    NodeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    Dialogue = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    PosX = table.Column<int>(type: "int", nullable: false),
                    PosY = table.Column<int>(type: "int", nullable: false),
                    BackPosX = table.Column<int>(type: "int", nullable: false),
                    BackPosY = table.Column<int>(type: "int", nullable: false),
                    FixX = table.Column<int>(type: "int", nullable: false),
                    FixY = table.Column<int>(type: "int", nullable: false),
                    MoveToMapId = table.Column<int>(type: "int", nullable: false),
                    MoveToNodeId = table.Column<int>(type: "int", nullable: false),
                    PatrolPos = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BornPoints = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    NameColor = table.Column<int>(type: "int", nullable: false),
                    SizeType = table.Column<int>(type: "int", nullable: false),
                    Toward = table.Column<int>(type: "int", nullable: false),
                    Resource = table.Column<int>(type: "int", nullable: false),
                    HandlerRange = table.Column<int>(type: "int", nullable: false),
                    Param1 = table.Column<int>(type: "int", nullable: false),
                    Param2 = table.Column<int>(type: "int", nullable: false),
                    Param3 = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Param4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Param5 = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Sort = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MapNodeInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "MapPhysicsTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    MapPhysicsTempName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    Grades = table.Column<int>(type: "int", nullable: false),
                    RefreshTime = table.Column<int>(type: "int", nullable: false),
                    Property1 = table.Column<int>(type: "int", nullable: false),
                    Property2 = table.Column<int>(type: "int", nullable: false),
                    Property3 = table.Column<int>(type: "int", nullable: false),
                    Property4 = table.Column<int>(type: "int", nullable: false),
                    Property5 = table.Column<int>(type: "int", nullable: false),
                    Property6 = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HeroGP = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MapPhysicsTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "MountTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MountType = table.Column<int>(type: "int", nullable: false),
                    Power = table.Column<int>(type: "int", nullable: false),
                    Intellect = table.Column<int>(type: "int", nullable: false),
                    Physique = table.Column<int>(type: "int", nullable: false),
                    Agility = table.Column<int>(type: "int", nullable: false),
                    ExpandLevel = table.Column<int>(type: "int", nullable: false),
                    Speed = table.Column<int>(type: "int", nullable: false),
                    AvatarPath = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NeedItemId = table.Column<int>(type: "int", nullable: false),
                    Property1 = table.Column<int>(type: "int", nullable: false),
                    Property2 = table.Column<int>(type: "int", nullable: false),
                    NeedMountGrade = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    SoulScore = table.Column<int>(type: "int", nullable: false),
                    Sort = table.Column<int>(type: "int", nullable: false),
                    IsFly = table.Column<int>(type: "int", nullable: false),
                    IsStand = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MountTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "PawnTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    Camp = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    NextLevelTemplateId = table.Column<int>(type: "int", nullable: false),
                    PawnName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    CrystalsConsume = table.Column<int>(type: "int", nullable: false),
                    GoldConsume = table.Column<int>(type: "int", nullable: false),
                    NeedBuilding = table.Column<int>(type: "int", nullable: false),
                    NeedTime = table.Column<int>(type: "int", nullable: false),
                    NeedPopulation = table.Column<int>(type: "int", nullable: false),
                    Live = table.Column<int>(type: "int", nullable: false),
                    Attack = table.Column<int>(type: "int", nullable: false),
                    Defence = table.Column<int>(type: "int", nullable: false),
                    MagicAttack = table.Column<int>(type: "int", nullable: false),
                    MagicDefence = table.Column<int>(type: "int", nullable: false),
                    ForceHit = table.Column<int>(type: "int", nullable: false),
                    Parry = table.Column<int>(type: "int", nullable: false),
                    Swf = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AttackType = table.Column<int>(type: "int", nullable: false),
                    DefaultSkill = table.Column<int>(type: "int", nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HighSkill = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HeroSkill = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AI = table.Column<int>(type: "int", nullable: false),
                    FireResi = table.Column<int>(type: "int", nullable: false),
                    WaterResi = table.Column<int>(type: "int", nullable: false),
                    ElectResi = table.Column<int>(type: "int", nullable: false),
                    WindResi = table.Column<int>(type: "int", nullable: false),
                    DarkResi = table.Column<int>(type: "int", nullable: false),
                    LightResi = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PawnTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "PetChallengeReward",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Ranking = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RewardType = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetChallengeReward", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "PetTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PetAvatar = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PetType = table.Column<int>(type: "int", nullable: false),
                    Quality = table.Column<int>(type: "int", nullable: false),
                    Power = table.Column<int>(type: "int", nullable: false),
                    Intel = table.Column<int>(type: "int", nullable: false),
                    Physi = table.Column<int>(type: "int", nullable: false),
                    Armor = table.Column<int>(type: "int", nullable: false),
                    PowerApt = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IntelApt = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PhysiApt = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ArmorApt = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MaxHp = table.Column<int>(type: "int", nullable: false),
                    GrowthRate = table.Column<int>(type: "int", nullable: false),
                    FireResi = table.Column<int>(type: "int", nullable: false),
                    WaterResi = table.Column<int>(type: "int", nullable: false),
                    ElectResi = table.Column<int>(type: "int", nullable: false),
                    WindResi = table.Column<int>(type: "int", nullable: false),
                    DarkResi = table.Column<int>(type: "int", nullable: false),
                    LightResi = table.Column<int>(type: "int", nullable: false),
                    FollowSkills = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ChangeSkills = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DefaultSkills = table.Column<int>(type: "int", nullable: false),
                    NeedGrade = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<int>(type: "int", nullable: false),
                    Property1 = table.Column<int>(type: "int", nullable: false),
                    Property2 = table.Column<int>(type: "int", nullable: false),
                    Property3 = table.Column<int>(type: "int", nullable: false),
                    Property4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Property5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Property6 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "PowCardSuiteTemInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Template1 = table.Column<int>(type: "int", nullable: false),
                    Template2 = table.Column<int>(type: "int", nullable: false),
                    Template3 = table.Column<int>(type: "int", nullable: false),
                    Template4 = table.Column<int>(type: "int", nullable: false),
                    Template5 = table.Column<int>(type: "int", nullable: false),
                    Template6 = table.Column<int>(type: "int", nullable: false),
                    Template7 = table.Column<int>(type: "int", nullable: false),
                    Template8 = table.Column<int>(type: "int", nullable: false),
                    Template1s = table.Column<int>(type: "int", nullable: false),
                    Template2s = table.Column<int>(type: "int", nullable: false),
                    Template3s = table.Column<int>(type: "int", nullable: false),
                    Template4s = table.Column<int>(type: "int", nullable: false),
                    Template5s = table.Column<int>(type: "int", nullable: false),
                    Template6s = table.Column<int>(type: "int", nullable: false),
                    Template7s = table.Column<int>(type: "int", nullable: false),
                    Template8s = table.Column<int>(type: "int", nullable: false),
                    Property1 = table.Column<int>(type: "int", nullable: false),
                    Property2 = table.Column<int>(type: "int", nullable: false),
                    Property3 = table.Column<int>(type: "int", nullable: false),
                    Property4 = table.Column<int>(type: "int", nullable: false),
                    Property5 = table.Column<int>(type: "int", nullable: false),
                    Property6 = table.Column<int>(type: "int", nullable: false),
                    Property7 = table.Column<int>(type: "int", nullable: false),
                    Property8 = table.Column<int>(type: "int", nullable: false),
                    fixvalue = table.Column<int>(type: "int", nullable: false),
                    percent = table.Column<int>(type: "int", nullable: false),
                    camptype = table.Column<int>(type: "int", nullable: false),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PowCardSuiteTemInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "PowcardTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Profile = table.Column<int>(type: "int", nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description1 = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Description2 = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Description3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SuiteId = table.Column<int>(type: "int", nullable: false),
                    BufId = table.Column<int>(type: "int", nullable: false),
                    add = table.Column<int>(type: "int", nullable: false),
                    fixvalue = table.Column<int>(type: "int", nullable: false),
                    percent = table.Column<int>(type: "int", nullable: false),
                    para1 = table.Column<int>(type: "int", nullable: false),
                    Pos = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PowcardTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "PrivilegeDrop",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    DropId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false),
                    Job = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivilegeDrop", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "QuestConditionInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    CondictionType = table.Column<int>(type: "int", nullable: false),
                    CondictionTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Para1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Para2 = table.Column<int>(type: "int", nullable: false),
                    Para3 = table.Column<int>(type: "int", nullable: false),
                    Para4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestConditionInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "QuestGoods",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    RewardItemID = table.Column<int>(type: "int", nullable: false),
                    IsSelect = table.Column<bool>(type: "bit", nullable: false),
                    RewardItemCount = table.Column<int>(type: "int", nullable: false),
                    ToJob = table.Column<int>(type: "int", nullable: false),
                    ValidDate = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestGoods", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "QuestTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateType = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Objective = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NeedFightId = table.Column<int>(type: "int", nullable: false),
                    NeedBuildingTemp = table.Column<int>(type: "int", nullable: false),
                    NeedItemTemp = table.Column<int>(type: "int", nullable: false),
                    NeedPos = table.Column<int>(type: "int", nullable: false),
                    NeedMinLevel = table.Column<int>(type: "int", nullable: false),
                    NeedMaxLevel = table.Column<int>(type: "int", nullable: false),
                    PreQuestId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsLeague = table.Column<bool>(type: "bit", nullable: false),
                    IsAuto = table.Column<bool>(type: "bit", nullable: false),
                    IsRepeat = table.Column<bool>(type: "bit", nullable: false),
                    IsLost = table.Column<bool>(type: "bit", nullable: false),
                    RepeatInterval = table.Column<int>(type: "int", nullable: false),
                    RepeatMax = table.Column<int>(type: "int", nullable: false),
                    RewardPlayGP = table.Column<int>(type: "int", nullable: false),
                    RewardHeroGP = table.Column<int>(type: "int", nullable: false),
                    RewardGold = table.Column<int>(type: "int", nullable: false),
                    RewardCrystal = table.Column<int>(type: "int", nullable: false),
                    RewardDower = table.Column<int>(type: "int", nullable: false),
                    RewardMoney = table.Column<int>(type: "int", nullable: false),
                    RewardConsortiaOffer = table.Column<int>(type: "int", nullable: false),
                    RewardPlayerOffer = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WeekSpace = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HourSpace = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RewardStrategy = table.Column<int>(type: "int", nullable: false),
                    Sort = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ShowType = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "RecoverInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Templateid = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    OneDayMax = table.Column<int>(type: "int", nullable: false),
                    Max = table.Column<int>(type: "int", nullable: false),
                    Grade = table.Column<int>(type: "int", nullable: false),
                    Gold = table.Column<int>(type: "int", nullable: false),
                    GoldPercent = table.Column<int>(type: "int", nullable: false),
                    ItemCount = table.Column<int>(type: "int", nullable: false),
                    ItemPercent = table.Column<int>(type: "int", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecoverInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "ReloginDrop",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    DropId = table.Column<int>(type: "int", nullable: false),
                    Times = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<int>(type: "int", nullable: false),
                    ValidDate = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReloginDrop", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "RewardConditionInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    CondictionType = table.Column<int>(type: "int", nullable: false),
                    CondictionTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Para1 = table.Column<int>(type: "int", nullable: false),
                    Para2 = table.Column<int>(type: "int", nullable: false),
                    Para3 = table.Column<int>(type: "int", nullable: false),
                    Para4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Para5 = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RewardConditionInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "RewardGoods",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    RewardItemID = table.Column<int>(type: "int", nullable: false),
                    RepeatMaxLevel = table.Column<int>(type: "int", nullable: false),
                    RepeatMinLevel = table.Column<int>(type: "int", nullable: false),
                    RepeatStep = table.Column<int>(type: "int", nullable: false),
                    RewardItemCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RewardGoods", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "RewardTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    NeedFightId = table.Column<int>(type: "int", nullable: false),
                    NeedMinLevel = table.Column<int>(type: "int", nullable: false),
                    NeedMaxLevel = table.Column<int>(type: "int", nullable: false),
                    IsLeague = table.Column<bool>(type: "bit", nullable: false),
                    RewardPlayGP = table.Column<int>(type: "int", nullable: false),
                    RewardGold = table.Column<int>(type: "int", nullable: false),
                    RewardStrategy = table.Column<int>(type: "int", nullable: false),
                    Rands = table.Column<int>(type: "int", nullable: false),
                    ShowType = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RewardTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "RuneTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RuneType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    Job = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RuneGrade = table.Column<int>(type: "int", nullable: false),
                    SkillTemplateId = table.Column<int>(type: "int", nullable: false),
                    RuneIndex = table.Column<int>(type: "int", nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NextRuneId = table.Column<int>(type: "int", nullable: false),
                    NeedGp = table.Column<int>(type: "int", nullable: false),
                    UseCount = table.Column<int>(type: "int", nullable: false),
                    NeedGrade = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuneTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "ServenLeadReward",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    RewardType = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServenLeadReward", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "ShopTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false),
                    ShopType = table.Column<int>(type: "int", nullable: false),
                    Area = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    Point = table.Column<int>(type: "int", nullable: false),
                    GiftToken = table.Column<int>(type: "int", nullable: false),
                    Gold = table.Column<int>(type: "int", nullable: false),
                    ConsortiaOffer = table.Column<int>(type: "int", nullable: false),
                    Honor = table.Column<int>(type: "int", nullable: false),
                    NeedGrades = table.Column<int>(type: "int", nullable: false),
                    MazeCoin = table.Column<int>(type: "int", nullable: false),
                    MazeLayers = table.Column<int>(type: "int", nullable: false),
                    MazeLayers2 = table.Column<int>(type: "int", nullable: false),
                    NeedConsortiaLevels = table.Column<int>(type: "int", nullable: false),
                    NeedMinVip = table.Column<int>(type: "int", nullable: false),
                    VIP0Count = table.Column<int>(type: "int", nullable: false),
                    VIP1Count = table.Column<int>(type: "int", nullable: false),
                    VIP2Count = table.Column<int>(type: "int", nullable: false),
                    VIP3Count = table.Column<int>(type: "int", nullable: false),
                    VIP4Count = table.Column<int>(type: "int", nullable: false),
                    VIP5Count = table.Column<int>(type: "int", nullable: false),
                    VIP6Count = table.Column<int>(type: "int", nullable: false),
                    FirstPrice = table.Column<int>(type: "int", nullable: false),
                    Discount = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<int>(type: "int", nullable: false),
                    Sort = table.Column<int>(type: "int", nullable: false),
                    IsHot = table.Column<bool>(type: "bit", nullable: false),
                    Labels = table.Column<int>(type: "int", nullable: false),
                    ValidDate = table.Column<int>(type: "int", nullable: false),
                    NeedGeste = table.Column<int>(type: "int", nullable: false),
                    Rands = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    LordsScore = table.Column<int>(type: "int", nullable: false),
                    NeedItem = table.Column<int>(type: "int", nullable: false),
                    MineScore = table.Column<int>(type: "int", nullable: false),
                    NeedMinGrade = table.Column<int>(type: "int", nullable: false),
                    NeedMaxGrade = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShopTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "SignDropInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    DropId = table.Column<int>(type: "int", nullable: false),
                    Times = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<int>(type: "int", nullable: false),
                    ValidDate = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignDropInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "SimpleTask",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TaskId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    IParam1 = table.Column<int>(type: "int", nullable: false),
                    IParam2 = table.Column<int>(type: "int", nullable: false),
                    IParam3 = table.Column<int>(type: "int", nullable: false),
                    IParam4 = table.Column<int>(type: "int", nullable: false),
                    IParam5 = table.Column<int>(type: "int", nullable: false),
                    SParam1 = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SimpleTask", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "SkillBufferTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false),
                    BufferName = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    AttackData = table.Column<int>(type: "int", nullable: false),
                    AddWay = table.Column<int>(type: "int", nullable: false),
                    AttackType = table.Column<int>(type: "int", nullable: false),
                    AttackObject = table.Column<int>(type: "int", nullable: false),
                    ValidCount = table.Column<int>(type: "int", nullable: false),
                    AttackWay = table.Column<int>(type: "int", nullable: false),
                    AttackValue = table.Column<int>(type: "int", nullable: false),
                    CountWay = table.Column<int>(type: "int", nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AddEffect = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ActionEffect = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ValuePercent = table.Column<int>(type: "int", nullable: false),
                    LastEffect = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PressCount = table.Column<int>(type: "int", nullable: false),
                    TalentEffIds = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SkillBufferTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "SkillPropertyTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    AddType = table.Column<bool>(type: "bit", nullable: false),
                    Power = table.Column<int>(type: "int", nullable: false),
                    Agility = table.Column<int>(type: "int", nullable: false),
                    Intellect = table.Column<int>(type: "int", nullable: false),
                    Captain = table.Column<int>(type: "int", nullable: false),
                    Physique = table.Column<int>(type: "int", nullable: false),
                    Attack = table.Column<int>(type: "int", nullable: false),
                    Defence = table.Column<int>(type: "int", nullable: false),
                    MagicAttack = table.Column<int>(type: "int", nullable: false),
                    MagicDefence = table.Column<int>(type: "int", nullable: false),
                    ForceHit = table.Column<int>(type: "int", nullable: false),
                    Live = table.Column<int>(type: "int", nullable: false),
                    Conat = table.Column<int>(type: "int", nullable: false),
                    Parry = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SkillPropertyTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "SkillTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Icons = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    Grades = table.Column<int>(type: "int", nullable: false),
                    PreTemplateId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NextTemplateId = table.Column<int>(type: "int", nullable: false),
                    NeedPlayerGrade = table.Column<int>(type: "int", nullable: false),
                    Index = table.Column<int>(type: "int", nullable: false),
                    UseWay = table.Column<int>(type: "int", nullable: false),
                    AppearTime = table.Column<int>(type: "int", nullable: false),
                    AcceptObject = table.Column<int>(type: "int", nullable: false),
                    ActionId = table.Column<int>(type: "int", nullable: false),
                    Cost = table.Column<int>(type: "int", nullable: false),
                    QTETime = table.Column<int>(type: "int", nullable: false),
                    Parameter1 = table.Column<int>(type: "int", nullable: false),
                    Parameter2 = table.Column<int>(type: "int", nullable: false),
                    Parameter3 = table.Column<int>(type: "int", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    BufferIds = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    ProperType = table.Column<int>(type: "int", nullable: false),
                    CountWay = table.Column<int>(type: "int", nullable: false),
                    CoolDown = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsUseOnDead = table.Column<int>(type: "int", nullable: false),
                    AppearCD = table.Column<int>(type: "int", nullable: false),
                    OwnRequirements = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SkillTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "SpecialTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    Grades = table.Column<int>(type: "int", nullable: false),
                    CurProperty = table.Column<int>(type: "int", nullable: false),
                    TarProperty = table.Column<int>(type: "int", nullable: false),
                    ChangeRandom = table.Column<int>(type: "int", nullable: false),
                    ChangeNumber = table.Column<int>(type: "int", nullable: false),
                    PawnMasterType = table.Column<int>(type: "int", nullable: false),
                    ResPath = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TakeRandom = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecialTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "StarTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    MasterType = table.Column<int>(type: "int", nullable: false),
                    SonType = table.Column<int>(type: "int", nullable: false),
                    NeedGrades = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Job = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Power = table.Column<int>(type: "int", nullable: false),
                    Agility = table.Column<int>(type: "int", nullable: false),
                    Intellect = table.Column<int>(type: "int", nullable: false),
                    Captain = table.Column<int>(type: "int", nullable: false),
                    Attack = table.Column<int>(type: "int", nullable: false),
                    Defence = table.Column<int>(type: "int", nullable: false),
                    Physique = table.Column<int>(type: "int", nullable: false),
                    MagicAttack = table.Column<int>(type: "int", nullable: false),
                    MagicDefence = table.Column<int>(type: "int", nullable: false),
                    ForceHit = table.Column<int>(type: "int", nullable: false),
                    Parry = table.Column<int>(type: "int", nullable: false),
                    Live = table.Column<int>(type: "int", nullable: false),
                    Conat = table.Column<int>(type: "int", nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Profile = table.Column<int>(type: "int", nullable: false),
                    SellGold = table.Column<int>(type: "int", nullable: false),
                    StarPoint = table.Column<int>(type: "int", nullable: false),
                    SellGp = table.Column<int>(type: "int", nullable: false),
                    DefaultSkill = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StarTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "SuiteTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Template1 = table.Column<int>(type: "int", nullable: false),
                    Template2 = table.Column<int>(type: "int", nullable: false),
                    Template3 = table.Column<int>(type: "int", nullable: false),
                    Template4 = table.Column<int>(type: "int", nullable: false),
                    Template5 = table.Column<int>(type: "int", nullable: false),
                    Template6 = table.Column<int>(type: "int", nullable: false),
                    Template7 = table.Column<int>(type: "int", nullable: false),
                    Template8 = table.Column<int>(type: "int", nullable: false),
                    Template1s = table.Column<int>(type: "int", nullable: false),
                    Template2s = table.Column<int>(type: "int", nullable: false),
                    Template3s = table.Column<int>(type: "int", nullable: false),
                    Template4s = table.Column<int>(type: "int", nullable: false),
                    Template5s = table.Column<int>(type: "int", nullable: false),
                    Template6s = table.Column<int>(type: "int", nullable: false),
                    Template7s = table.Column<int>(type: "int", nullable: false),
                    Template8s = table.Column<int>(type: "int", nullable: false),
                    Property1 = table.Column<int>(type: "int", nullable: false),
                    Property2 = table.Column<int>(type: "int", nullable: false),
                    Property3 = table.Column<int>(type: "int", nullable: false),
                    Property4 = table.Column<int>(type: "int", nullable: false),
                    Property5 = table.Column<int>(type: "int", nullable: false),
                    Property6 = table.Column<int>(type: "int", nullable: false),
                    Property7 = table.Column<int>(type: "int", nullable: false),
                    Property8 = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SuiteTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "TalentEffectTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    EffSkillType = table.Column<int>(type: "int", nullable: false),
                    EffSpPercent = table.Column<int>(type: "int", nullable: false),
                    EffSpValue = table.Column<int>(type: "int", nullable: false),
                    EffDamPercent = table.Column<int>(type: "int", nullable: false),
                    EffDamValue = table.Column<int>(type: "int", nullable: false),
                    EffCdPercent = table.Column<int>(type: "int", nullable: false),
                    EffCdValue = table.Column<int>(type: "int", nullable: false),
                    EffCtPercent = table.Column<int>(type: "int", nullable: false),
                    EffCtValue = table.Column<int>(type: "int", nullable: false),
                    EffCriValue = table.Column<int>(type: "int", nullable: false),
                    EffAttackObject = table.Column<int>(type: "int", nullable: false),
                    EffBuffer = table.Column<int>(type: "int", nullable: false),
                    EffBufferIds = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EffBufferType = table.Column<int>(type: "int", nullable: false),
                    EffBuffPercent = table.Column<int>(type: "int", nullable: false),
                    EffBuffValue = table.Column<int>(type: "int", nullable: false),
                    EffRandPercent = table.Column<int>(type: "int", nullable: false),
                    EffRandValue = table.Column<int>(type: "int", nullable: false),
                    EffCountPercent = table.Column<int>(type: "int", nullable: false),
                    EffCountValue = table.Column<int>(type: "int", nullable: false),
                    EffIsActive = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TalentEffectTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "TimeDropInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    DropId = table.Column<int>(type: "int", nullable: false),
                    Grade = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<int>(type: "int", nullable: false),
                    Job = table.Column<int>(type: "int", nullable: false),
                    ValidDate = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimeDropInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "TollgateAreaReward",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    DropId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    Area = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TollgateAreaReward", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "TollgateBossReward",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    DropId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    Floor = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TollgateBossReward", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "TollgateLuckyReward",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TollgateLuckyReward", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "TollgateScoreReward",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    DropId = table.Column<int>(type: "int", nullable: false),
                    Order = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TollgateScoreReward", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "TransformInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TransformId = table.Column<int>(type: "int", nullable: false),
                    Material1 = table.Column<int>(type: "int", nullable: false),
                    Material2 = table.Column<int>(type: "int", nullable: false),
                    Material3 = table.Column<int>(type: "int", nullable: false),
                    Material4 = table.Column<int>(type: "int", nullable: false),
                    Material5 = table.Column<int>(type: "int", nullable: false),
                    Material6 = table.Column<int>(type: "int", nullable: false),
                    Material7 = table.Column<int>(type: "int", nullable: false),
                    Material8 = table.Column<int>(type: "int", nullable: false),
                    CostGold = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransformInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "UpGradeTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false),
                    Types = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Grades = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<int>(type: "int", nullable: false),
                    ActiveObject = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UpGradeTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "VehicleBuffTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EffectType = table.Column<int>(type: "int", nullable: false),
                    EffectValue = table.Column<int>(type: "int", nullable: false),
                    EffectPercent = table.Column<int>(type: "int", nullable: false),
                    TogglePercent = table.Column<int>(type: "int", nullable: false),
                    PrepareTime = table.Column<int>(type: "int", nullable: false),
                    Duration = table.Column<int>(type: "int", nullable: false),
                    Interval = table.Column<int>(type: "int", nullable: false),
                    LastEffect = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleBuffTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "VehicleObjectTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Attack = table.Column<int>(type: "int", nullable: false),
                    NeedDiamond = table.Column<int>(type: "int", nullable: false),
                    Defence = table.Column<int>(type: "int", nullable: false),
                    Hp = table.Column<int>(type: "int", nullable: false),
                    Dodge = table.Column<int>(type: "int", nullable: false),
                    GeniusSkill = table.Column<int>(type: "int", nullable: false),
                    NormalSkill = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Avatar = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NeedGrades = table.Column<int>(type: "int", nullable: false),
                    Speed = table.Column<int>(type: "int", nullable: false),
                    Sort = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleObjectTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "VehicleSkillTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    ActionId = table.Column<int>(type: "int", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Icons = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CastTime = table.Column<int>(type: "int", nullable: false),
                    CoolDown = table.Column<int>(type: "int", nullable: false),
                    InjuryEffect = table.Column<int>(type: "int", nullable: false),
                    IFF = table.Column<int>(type: "int", nullable: false),
                    Power = table.Column<int>(type: "int", nullable: false),
                    Power2 = table.Column<int>(type: "int", nullable: false),
                    Maximum = table.Column<int>(type: "int", nullable: false),
                    AttackRange = table.Column<int>(type: "int", nullable: false),
                    DamageCoverage = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Buffs = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleSkillTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "VipDropInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    site = table.Column<int>(type: "int", nullable: false),
                    itemId = table.Column<int>(type: "int", nullable: false),
                    count = table.Column<int>(type: "int", nullable: false),
                    ValidDate = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VipDropInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateTable(
                name: "VipPrerogativeTempInfo",
                columns: table => new
                {
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    id = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    type = table.Column<int>(type: "int", nullable: false),
                    grade = table.Column<int>(type: "int", nullable: false),
                    para1 = table.Column<int>(type: "int", nullable: false),
                    para2 = table.Column<int>(type: "int", nullable: false),
                    para3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VipPrerogativeTempInfo", x => x.RowNumber);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActionTempInfo_ActionId",
                table: "ActionTempInfo",
                column: "ActionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActiveTempInfo_TemplateId",
                table: "ActiveTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppellInfo_TemplateId",
                table: "AppellInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BuildingTempInfo_TemplateId",
                table: "BuildingTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CampaignBufferTempInfo_TemplateId",
                table: "CampaignBufferTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CampaignDataInfo_Id",
                table: "CampaignDataInfo",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CampaignInfo_CampaignId",
                table: "CampaignInfo",
                column: "CampaignId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComposeTempInfo_Id",
                table: "ComposeTempInfo",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConsortiaLevelInfo_TemplateId",
                table: "ConsortiaLevelInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EffectTempInfo_TemplateId",
                table: "EffectTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FishTemplateInfo_TemplateId",
                table: "FishTemplateInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameHeroTempInfo_TemplateId",
                table: "GameHeroTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuideValueTemp_Id",
                table: "GuideValueTemp",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HeroAi_ID",
                table: "HeroAi",
                column: "ID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ItemTempInfo_TemplateId",
                table: "ItemTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KingContract_Id",
                table: "KingContract",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeedTempInfo_TemplateId",
                table: "LeedTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MapInfo_Id",
                table: "MapInfo",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MapNodeInfo_Id",
                table: "MapNodeInfo",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MapPhysicsTempInfo_TemplateId",
                table: "MapPhysicsTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MountTempInfo_TemplateId",
                table: "MountTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PawnTempInfo_TemplateId",
                table: "PawnTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetTempInfo_TemplateId",
                table: "PetTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PowCardSuiteTemInfo_TemplateId",
                table: "PowCardSuiteTemInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PowcardTempInfo_TemplateId",
                table: "PowcardTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuestTempInfo_TemplateId",
                table: "QuestTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecoverInfo_Templateid",
                table: "RecoverInfo",
                column: "Templateid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardConditionInfo_TemplateId",
                table: "RewardConditionInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardTempInfo_TemplateId",
                table: "RewardTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RuneTempInfo_TemplateId",
                table: "RuneTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShopTempInfo_Id",
                table: "ShopTempInfo",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SimpleTask_TaskId",
                table: "SimpleTask",
                column: "TaskId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SkillBufferTempInfo_Id",
                table: "SkillBufferTempInfo",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SkillPropertyTempInfo_TemplateId",
                table: "SkillPropertyTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SkillTempInfo_TemplateId",
                table: "SkillTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SpecialTempInfo_TemplateId",
                table: "SpecialTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StarTempInfo_TemplateId",
                table: "StarTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SuiteTempInfo_TemplateId",
                table: "SuiteTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TalentEffectTempInfo_TemplateId",
                table: "TalentEffectTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TollgateLuckyReward_TemplateId",
                table: "TollgateLuckyReward",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransformInfo_TransformId",
                table: "TransformInfo",
                column: "TransformId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UpGradeTempInfo_Id",
                table: "UpGradeTempInfo",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VehicleBuffTempInfo_TemplateId",
                table: "VehicleBuffTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VehicleObjectTempInfo_TemplateId",
                table: "VehicleObjectTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VehicleSkillTempInfo_TemplateId",
                table: "VehicleSkillTempInfo",
                column: "TemplateId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VipPrerogativeTempInfo_id",
                table: "VipPrerogativeTempInfo",
                column: "id",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActionInfo");

            migrationBuilder.DropTable(
                name: "ActionTempInfo");

            migrationBuilder.DropTable(
                name: "ActiveTempInfo");

            migrationBuilder.DropTable(
                name: "AppellInfo");

            migrationBuilder.DropTable(
                name: "BottleItem");

            migrationBuilder.DropTable(
                name: "BuildingTempInfo");

            migrationBuilder.DropTable(
                name: "CampaignBufferTempInfo");

            migrationBuilder.DropTable(
                name: "CampaignDataInfo");

            migrationBuilder.DropTable(
                name: "CampaignInfo");

            migrationBuilder.DropTable(
                name: "ComposeTempInfo");

            migrationBuilder.DropTable(
                name: "ConfigInfo");

            migrationBuilder.DropTable(
                name: "ConsortiaLevelInfo");

            migrationBuilder.DropTable(
                name: "DistrictDropInfo");

            migrationBuilder.DropTable(
                name: "DropViewInfo");

            migrationBuilder.DropTable(
                name: "EffectTempInfo");

            migrationBuilder.DropTable(
                name: "FirstChageItem");

            migrationBuilder.DropTable(
                name: "FishTemplateInfo");

            migrationBuilder.DropTable(
                name: "GameHeroTempInfo");

            migrationBuilder.DropTable(
                name: "GradeDropInfo");

            migrationBuilder.DropTable(
                name: "GuideValueTemp");

            migrationBuilder.DropTable(
                name: "HeroAi");

            migrationBuilder.DropTable(
                name: "ItemTempInfo");

            migrationBuilder.DropTable(
                name: "KingContract");

            migrationBuilder.DropTable(
                name: "LeedDropInfo");

            migrationBuilder.DropTable(
                name: "LeedTempInfo");

            migrationBuilder.DropTable(
                name: "MapInfo");

            migrationBuilder.DropTable(
                name: "MapNodeInfo");

            migrationBuilder.DropTable(
                name: "MapPhysicsTempInfo");

            migrationBuilder.DropTable(
                name: "MountTempInfo");

            migrationBuilder.DropTable(
                name: "PawnTempInfo");

            migrationBuilder.DropTable(
                name: "PetChallengeReward");

            migrationBuilder.DropTable(
                name: "PetTempInfo");

            migrationBuilder.DropTable(
                name: "PowCardSuiteTemInfo");

            migrationBuilder.DropTable(
                name: "PowcardTempInfo");

            migrationBuilder.DropTable(
                name: "PrivilegeDrop");

            migrationBuilder.DropTable(
                name: "QuestConditionInfo");

            migrationBuilder.DropTable(
                name: "QuestGoods");

            migrationBuilder.DropTable(
                name: "QuestTempInfo");

            migrationBuilder.DropTable(
                name: "RecoverInfo");

            migrationBuilder.DropTable(
                name: "ReloginDrop");

            migrationBuilder.DropTable(
                name: "RewardConditionInfo");

            migrationBuilder.DropTable(
                name: "RewardGoods");

            migrationBuilder.DropTable(
                name: "RewardTempInfo");

            migrationBuilder.DropTable(
                name: "RuneTempInfo");

            migrationBuilder.DropTable(
                name: "ServenLeadReward");

            migrationBuilder.DropTable(
                name: "ShopTempInfo");

            migrationBuilder.DropTable(
                name: "SignDropInfo");

            migrationBuilder.DropTable(
                name: "SimpleTask");

            migrationBuilder.DropTable(
                name: "SkillBufferTempInfo");

            migrationBuilder.DropTable(
                name: "SkillPropertyTempInfo");

            migrationBuilder.DropTable(
                name: "SkillTempInfo");

            migrationBuilder.DropTable(
                name: "SpecialTempInfo");

            migrationBuilder.DropTable(
                name: "StarTempInfo");

            migrationBuilder.DropTable(
                name: "SuiteTempInfo");

            migrationBuilder.DropTable(
                name: "TalentEffectTempInfo");

            migrationBuilder.DropTable(
                name: "TimeDropInfo");

            migrationBuilder.DropTable(
                name: "TollgateAreaReward");

            migrationBuilder.DropTable(
                name: "TollgateBossReward");

            migrationBuilder.DropTable(
                name: "TollgateLuckyReward");

            migrationBuilder.DropTable(
                name: "TollgateScoreReward");

            migrationBuilder.DropTable(
                name: "TransformInfo");

            migrationBuilder.DropTable(
                name: "UpGradeTempInfo");

            migrationBuilder.DropTable(
                name: "VehicleBuffTempInfo");

            migrationBuilder.DropTable(
                name: "VehicleObjectTempInfo");

            migrationBuilder.DropTable(
                name: "VehicleSkillTempInfo");

            migrationBuilder.DropTable(
                name: "VipDropInfo");

            migrationBuilder.DropTable(
                name: "VipPrerogativeTempInfo");
        }
    }
}
