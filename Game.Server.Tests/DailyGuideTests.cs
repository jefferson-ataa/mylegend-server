using com.road.yishi.proto.chat;
using com.road.yishi.proto.leed;
using Game.Server.Enums;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class DailyGuideTests
{
    private static readonly DateTimeOffset Evening = new DateTimeOffset(2026, 10, 11, 22, 53, 1, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 10, 11, 22, 53, 1))).ToUniversalTime();

    [Fact]
    public void TheDailyLoginCompletesTheFirstTaskAndTheListShowsEveryTaskAsInTheCapture()
    {
        var clock = new ManualClock(Evening);
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);

        var raised = TestDailyGuide.Create(clock).Count(player, LeedType.DailyLogin, send: false);
        var list = TestDailyGuide.Packets(clock).All(player);

        Assert.Empty(session.Sent);
        Assert.Equal("O seu nível de atividade elevou para 5", Assert.IsType<ChatChannelMsg>(raised).EncodeMsg);
        Assert.Equal(3, raised.Channel);
        Assert.Equal((0, 5), (list.leedProcess, list.totalNum));
        Assert.Equal([33, 28, 27, 25, 24, 23, 22, 20, 19, 18, 17, 16, 15, 13, 12, 10, 9, 8, 5, 4, 1], list.Leeds.Select(leed => leed.TemplateId));
        Assert.All(list.Leeds, leed => Assert.Equal((player.PlayerId, "2026-10-11 22:53:01"), (leed.UserId, leed.BeginDate)));
        Assert.Equal((1, true), (list.Leeds[^1].CurrentCount, list.Leeds[^1].IsComplete));
        Assert.All(list.Leeds.SkipLast(1), leed => Assert.Equal((0, false), (leed.CurrentCount, leed.IsComplete)));
    }

    [Fact]
    public void ACampaignAfterTheLoginRaisesTheActivityToTenAndSendsOnlyThatTask()
    {
        var clock = new ManualClock(Evening);
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        var guide = TestDailyGuide.Create(clock);

        guide.Count(player, LeedType.DailyLogin, send: false);
        var raised = guide.Count(player, LeedType.SingleCampaign);

        var (opcode, message) = Assert.Single(session.Sent);
        var updated = Assert.IsType<LeedUpdatedRspMsg>(message);
        var leed = Assert.Single(updated.Leeds);

        Assert.Equal(Opcode.LeedUpdated, opcode);
        Assert.Equal((4, 1, true, 10), (leed.TemplateId, leed.CurrentCount, leed.IsComplete, updated.totalNum));
        Assert.Equal("O seu nível de atividade elevou para 10", raised!.EncodeMsg);

        session.Sent.Clear();

        Assert.Null(guide.Count(player, LeedType.SingleCampaign));
        Assert.Empty(session.Sent);
    }

    [Fact]
    public void ATaskOfTenStepsCountsWithoutRaisingUntilTheLast()
    {
        var clock = new ManualClock(Evening);
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        var guide = TestDailyGuide.Create(clock);

        for (var step = 1; step < 10; step++)
        {
            Assert.Null(guide.Count(player, LeedType.ChallengePlayer));
        }

        Assert.NotNull(guide.Count(player, LeedType.ChallengePlayer));

        var counts = session.Sent.Select(sent => Assert.Single(((LeedUpdatedRspMsg)sent.Message!).Leeds).CurrentCount);

        Assert.Equal(Enumerable.Range(1, 10), counts);
    }

    [Fact]
    public void TheTasksCountAgainAfterFiveInTheMorning()
    {
        var clock = new ManualClock(Evening);
        var player = TestPlayers.Heroi(new RecordingSession());
        var guide = TestDailyGuide.Create(clock);
        var packets = TestDailyGuide.Packets(clock);

        guide.Count(player, LeedType.DailyLogin, send: false);
        guide.Count(player, LeedType.SpendDiamonds, send: false);

        Assert.Equal(15, packets.All(player).totalNum);

        clock.Advance(TimeSpan.FromHours(6));

        Assert.Equal(15, packets.All(player).totalNum);

        clock.Advance(TimeSpan.FromHours(1));
        var tomorrow = packets.All(player);

        Assert.Equal(0, tomorrow.totalNum);
        Assert.All(tomorrow.Leeds, leed => Assert.Equal((0, false, "2026-10-12 05:00:00"), (leed.CurrentCount, leed.IsComplete, leed.BeginDate)));

        Assert.NotNull(guide.Count(player, LeedType.DailyLogin, send: false));
        Assert.Equal(5, packets.All(player).totalNum);
    }
}
