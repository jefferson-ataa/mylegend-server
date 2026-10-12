using Game.Server.GameObjects;
using Game.Server.Packets.Sending;
using Game.Server.Quests;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests.TestSupport;

internal static class TestQuests
{
    internal static QuestTracker Tracker() =>
        new(TestTemplates.Catalog(), TestRules.Default, new QuestPackets(TimeProvider.System), NullLogger<QuestTracker>.Instance);

    internal static void Accept(GamePlayer player, PlayerQuests.Quest quest)
    {
        player.Quests.Add(quest);
        Tracker().Track(player, quest.QuestId);
    }

    internal static GamePlayer Listened(GamePlayer player, TimeProvider? clock = null)
    {
        Tracker().Attach(player);
        TestDailyGuide.Create(clock).Attach(player);

        return player;
    }
}
