using System.Globalization;
using com.road.yishi.proto.quest;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class RepeatableQuestTests
{
    [Fact]
    public async Task ARepeatableQuestComesBackUpToRepeatMaxTimesADayAndAgainAfterFiveInTheMorning()
    {
        var clock = new ManualClock(new DateTimeOffset(2026, 10, 12, 12, 0, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 10, 12, 12, 0, 0))).ToUniversalTime());
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);

        await AcceptAsync(player, clock);
        await FinishAsync(player, clock);

        var done = player.Quests.Find(300)!;

        Assert.Equal((false, 1), (done.Accepted, done.RepeatFinish));
        Assert.True(player.Profile.HasFinishedQuest(300));

        await AcceptAsync(player, clock);
        await FinishAsync(player, clock);
        await AcceptAsync(player, clock);

        Assert.Equal((false, 2), (player.Quests.Find(300)!.Accepted, player.Quests.Find(300)!.RepeatFinish));

        clock.Advance(TimeSpan.FromHours(16));
        await AcceptAsync(player, clock);

        Assert.False(player.Quests.Find(300)!.Accepted);

        clock.Advance(TimeSpan.FromHours(1));
        await AcceptAsync(player, clock);

        Assert.Equal((true, 0), (player.Quests.Find(300)!.Accepted, player.Quests.Find(300)!.RepeatFinish));

        await FinishAsync(player, clock);

        Assert.Equal(1, player.Quests.Find(300)!.RepeatFinish);

        var login = new QuestPackets(clock).Updated(player, player.Quests.All).Quests.Single(quest => quest.TemplateId == 300);

        Assert.False(login.IsAccept);
        Assert.Equal(clock.GetLocalNow().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), login.CompletedDate);
    }

    [Fact]
    public async Task ACompletedRepeatableStopsListeningUntilItIsAcceptedAgain()
    {
        var clock = new ManualClock(DateTimeOffset.UtcNow);
        var player = TestPlayers.Heroi(new RecordingSession());
        await AcceptAsync(player, clock);

        Assert.NotNull(player.Quests.Tracked(300));

        await FinishAsync(player, clock);

        Assert.Null(player.Quests.Tracked(300));
    }

    private static ValueTask AcceptAsync(GamePlayer player, TimeProvider clock)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return new QuestAddHandler(
                TestTemplates.Catalog(),
                TestRules.Default,
                clock,
                new QuestPackets(clock),
                TestCampaignNodes.Scripts,
                TestQuests.Tracker(),
                TestCampaignNodes.ScriptPackets(),
                NullLogger<QuestAddHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.QuestAdd), new QuestAddedMsg { QuestIds = [300] });
    }

    private static ValueTask FinishAsync(GamePlayer player, TimeProvider clock)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return new QuestFinishHandler(
                TestTemplates.Catalog(),
                TestRules.Default,
                clock,
                new QuestPackets(clock),
                new PlayerPackets(TestTemplates.Catalog()),
                TestServices.OfflineBuildingCreator(),
                TestServices.OfflineItemCreator(),
                new ItemPackets(TestRules.Default),
                new BuildQueuePackets(clock),
                TestQuests.Tracker(),
                NullLogger<QuestFinishHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.QuestFinish), new QuestFinishedReqMsg { TemplateId = 300 });
    }
}
