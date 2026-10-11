namespace Game.Server.Players.Creation;

public static class StarterKit
{
    public const int Sex = 1;
    public const int Pic = 2;
    public const int Camp = 1;
    public const int Job = 2;
    public const int Grades = 7;
    public const int Gp = 966;
    public const int GiftToken = 2;
    public const int NoviceProcess = 25500;
    public const int QuestSiteLength = 255;

    public const int CastleMapId = 100000031;
    public const int CastleType = 1;
    public const int CastleState = 1;
    public const int CastleLeftEnergy = 500;
    public const int CastleGold = 10000;
    public const int CastleCrystals = 1000;

    public const int FirstBuildOrderId = 1;
    public const int FirstBuildOrderType = 1;

    public static readonly (int PosX, int PosY) CastleOrigin = (26, 46);

    public static readonly IReadOnlyList<BuildingEntry> Buildings =
    [
        new(40201, 0, 0),
        new(120101, 900, 0),
        new(90103, 0, 5),
    ];

    public sealed record BuildingEntry(int TemplateId, int Property1, int Property2);

    public static byte[] CreateQuestSite()
    {
        var questSite = new byte[QuestSiteLength];

        questSite[1] = 2;
        questSite[3] = 32;
        questSite[4] = 128;
        questSite[5] = 16;
        questSite[6] = 14;
        questSite[7] = 8;
        questSite[8] = 32;

        return questSite;
    }
}
