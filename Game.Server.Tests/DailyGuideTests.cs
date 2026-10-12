using com.road.yishi.proto.chat;
using com.road.yishi.proto.leed;
using Game.Server.Enums;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class DailyGuideTests
{
    private static readonly DateTimeOffset Evening = new DateTimeOffset(2026, 10, 11, 22, 53, 1, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 10, 11, 22, 53, 1))).ToUniversalTime();

    [Fact]
    public void TheLoginCompletesTheDailyLoginSilentlyAndTheListShowsEveryTaskAsInTheCapture()
    {
        var clock = new ManualClock(Evening);
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, clock: clock);

        player.OnLoggedIn();
        var list = TestDailyGuide.Packets(clock).All(player);

        Assert.Empty(session.Sent);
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
        var player = TestPlayers.Heroi(session, clock: clock);

        player.OnLoggedIn();
        player.LoginDataSent = true;
        player.OnCampaignCompleted(1011);

        var sent = session.Sent.ToList();
        var updated = Assert.IsType<LeedUpdatedRspMsg>(sent[0].Message);
        var leed = Assert.Single(updated.Leeds);

        Assert.Equal([Opcode.LeedUpdated, Opcode.ChatChannel], sent.Select(packet => packet.Opcode));
        Assert.Equal((4, 1, true, 10), (leed.TemplateId, leed.CurrentCount, leed.IsComplete, updated.totalNum));
        Assert.Equal((3, "O seu nível de atividade elevou para 10"), (Assert.IsType<ChatChannelMsg>(sent[1].Message).Channel, ((ChatChannelMsg)sent[1].Message!).EncodeMsg));

        session.Sent.Clear();
        player.OnCampaignCompleted(1011);

        Assert.Empty(session.Sent);
    }

    [Fact]
    public void ATaskOfTenStepsCompletesOnlyOnTheLast()
    {
        var clock = new ManualClock(Evening);
        var player = TestPlayers.Heroi(new RecordingSession(), clock: clock);
        var guide = TestDailyGuide.Create(clock);

        var steps = Enumerable.Range(1, 10).Select(_ => guide.Count(player, LeedType.ChallengePlayer)!).ToList();

        Assert.Equal(Enumerable.Range(1, 10), steps.Select(leed => leed.CurrentCount));
        Assert.Equal(Enumerable.Range(1, 10).Select(step => step == 10), steps.Select(leed => leed.IsComplete));
        Assert.Null(guide.Count(player, LeedType.ChallengePlayer));
    }

    [Fact]
    public void TheTasksCountAgainAfterFiveInTheMorning()
    {
        var clock = new ManualClock(Evening);
        var player = TestPlayers.Heroi(new RecordingSession(), clock: clock);
        var packets = TestDailyGuide.Packets(clock);

        player.OnLoggedIn();
        player.OnDiamondsSpent(2);

        Assert.Equal(15, packets.All(player).totalNum);

        clock.Advance(TimeSpan.FromHours(6));

        Assert.Equal(15, packets.All(player).totalNum);

        clock.Advance(TimeSpan.FromHours(1));
        var tomorrow = packets.All(player);

        Assert.Equal(0, tomorrow.totalNum);
        Assert.All(tomorrow.Leeds, leed => Assert.Equal((0, false, "2026-10-12 05:00:00"), (leed.CurrentCount, leed.IsComplete, leed.BeginDate)));

        player.OnLoggedIn();

        Assert.Equal(5, packets.All(player).totalNum);
    }
}
