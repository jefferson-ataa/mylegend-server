using Game.Server.GameObjects;


namespace Game.Server.Tests.TestSupport;

internal static class TestPlayers
{
    internal static GamePlayer Heroi(
        RecordingSession session,
        DateTime? orderBeginUtc = null,
        int orderNeedTime = 0,
        int loginState = 0,
        int gold = 10000,
        DateTime? goldAccruedAt = null,
        IEnumerable<PlayerItems.Item>? items = null,
        int weary = 0,
        string nickName = "Heroi",
        int point = 0,
        TimeProvider? clock = null)
    {
        var player = new GamePlayer(1);
        var questSite = new byte[255];
        questSite[1] = 2;

        player.Add(new PlayerProfile(nickName, 1, 2, 1, 2, 7, 966, 0, point, 2, 25500, questSite, loginState, weary: weary, wearyRechargedAt: DateTime.Now));
        player.Add(new PlayerCastle(765959, "Heroi", 100000031, 26, 46, 0, 1, 1, 500, 0, gold, 1000, goldAccruedAt ?? DateTime.UtcNow));
        player.Add(new PlayerBuildings([
            new PlayerBuildings.Building(5271, 40201, 0, 0),
            new PlayerBuildings.Building(5270, 120101, 900, 0),
            new PlayerBuildings.Building(5269, 90103, 0, 5),
        ]));
        player.Add(new PlayerBuildQueue([new PlayerBuildQueue.Order(10, 1, 1, orderBeginUtc ?? DateTime.UtcNow, orderNeedTime)]));
        player.Add(new PlayerLeeds([]));
        player.Add(new PlayerCampaignRanks(new Dictionary<int, int>()));
        player.Add(new PlayerQuests([new PlayerQuests.Quest(80, 0, 0, 0, 0, 0, new DateTime(2026, 10, 11, 18, 30, 0, DateTimeKind.Utc))]));
        player.Add(new PlayerPawns([]));
        player.Add(new PlayerLands([]));
        player.Add(new PlayerItems(items ?? []));
        player.Bind(session);

        return TestQuests.Listened(player, clock);
    }

    internal static GamePlayer Novato(RecordingSession session)
    {
        var player = new GamePlayer(2);

        player.Add(new PlayerProfile("Novato", 1, 2, 1, 2, 1, 0, 0, 0, 0, 0, new byte[255], 0));
        player.Add(new PlayerCastle(765960, "Novato", 100000031, 27, 46, 0, 1, 1, 500, 0, 0, 0, DateTime.UtcNow));
        player.Add(new PlayerBuildings([]));
        player.Add(new PlayerBuildQueue([]));
        player.Add(new PlayerQuests([]));
        player.Add(new PlayerLeeds([]));
        player.Add(new PlayerCampaignRanks(new Dictionary<int, int>()));
        player.Add(new PlayerPawns([]));
        player.Add(new PlayerLands([]));
        player.Add(new PlayerItems([]));
        player.Bind(session);

        return TestQuests.Listened(player);
    }
}
