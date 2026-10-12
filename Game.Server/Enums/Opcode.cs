namespace Game.Server.Enums;

public enum Opcode : ushort
{
    LoginGateway = 20001,
    LoginOther = 3842,
    PlayerInfo = 3,
    LoginLoadReq = 8224,

    LoadCastle = 4153,
    LoadBuild = 4154,
    LoadBuildOrder = 4155,
    LoadFriendList = 4156,
    LoadWater = 4157,
    SendSysProperty = 4160,
    PlayerAasRefresh = 4173,
    ChallengeTime = 4176,
    SendVersion = 4233,
    SnsReq = 4245,

    IsTakeChallengeReward = 4244,
    IsTakeCrossScoreReward = 4481,
    PetRankReward = 4613,

    PlayerLoginState = 6,
    PlayerClientState = 5035,
    CampaignTraining = 5127,
    CampaignMove = 5124,
    RoomCreated = 125,
    RoomEnter = 21,
    CampaignNodeList = 127,
    OuterCityPhysics = 8201,
    OuterCityPhysicList = 4129,
    OuterCityArmies = 5181,
    OuterCityArmyGrid = 169,
    ArmySerial = 150,
    ArmyPawnUpdated = 100,
    EnterCastle = 8747,

    InviteInfoList = 8209,
    ShopHasBuy = 8218,
    LuckyRefresh = 8320,
    LeedClient = 8322,
    RefiningSoulRefresh = 8466,
    MountAvatarList = 8530,
    FashionInfo = 8625,

    PlayerNovice = 5017,
    QuestUpdated = 112,
    QuestAdd = 5012,
    QuestFinish = 5014,
    QuestFinished = 52,
    BuildingInit = 8281,

    CastleUpdateReq = 5015,
    CastleUpdate = 109,

    BuildingUpgrade = 8203,
    LoadBuildOrderReq = 8279,
    BuildingInfoList = 4130,
    BuildingOrderInfo = 151,
    BuildingOrderSend = 4187,
}
