using com.road.yishi.proto.quest;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Quests;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class QuestTrackerTests
{
    [Theory]
    [InlineData(1, typeof(OwnGradeCondition))]
    [InlineData(2, typeof(BuildingGradeCondition))]
    [InlineData(3, typeof(RecruitPawnCondition))]
    [InlineData(7, typeof(OccupyLandCondition))]
    [InlineData(14, typeof(CompleteCampaignCondition))]
    [InlineData(23, typeof(TutorialStepCondition))]
    [InlineData(27, typeof(ItemCondition))]
    [InlineData(92, typeof(UntrackedCountCondition))]
    [InlineData(5, typeof(ClientOnlyCondition))]
    [InlineData(999, typeof(UncheckedCondition))]
    public void EachConditionTypeBecomesItsOwnClass(int type, Type expected)
    {
        var tracker = TestQuests.Tracker();
        var quest = new BaseQuest(new QuestTempInfo { TemplateId = 1 }, [new QuestConditionInfo { CondictionType = type, Para1 = "0" }], tracker.CreateCondition);

        Assert.IsType(expected, Assert.Single(quest.Conditions));
    }

    [Fact]
    public void RecruitingCountsOnlyTheTroopTypeOfTheCondition()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        TestQuests.Accept(player, new PlayerQuests.Quest(52, 0, 0, 0, 0, 0, DateTime.UtcNow));

        player.OnPawnsRecruited(2, 50);

        Assert.Empty(session.Sent);

        player.OnPawnsRecruited(1, 150);
        player.OnPawnsRecruited(1, 50);

        Assert.Equal([150, 200], session.Sent.Select(sent => Assert.Single(Assert.IsType<QuestUpdatedRspMsg>(sent.Message).Quests).Condition1));
        Assert.True(player.Quests.Tracked(52)!.IsCompleted(player));
    }

    [Fact]
    public void AnUntrackedQuestNoLongerListens()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        TestQuests.Accept(player, new PlayerQuests.Quest(70, 0, 0, 0, 0, 0, DateTime.UtcNow));

        TestQuests.Tracker().Untrack(player, 70);
        player.OnCampaignCompleted(1001);

        Assert.Empty(session.Sent);
        Assert.Equal(0, player.Quests.Find(70)!.Condition1);
    }

    [Fact]
    public void InOneEventTheQuestsAnswerBeforeTheDailyGuide()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        TestQuests.Accept(player, new PlayerQuests.Quest(60, 0, 0, 0, 0, 0, DateTime.UtcNow));
        player.LoginDataSent = true;

        player.OnLandOccupied(2006);

        Assert.Equal([Opcode.QuestUpdated, Opcode.LeedUpdated, Opcode.ChatChannel], session.Sent.Select(sent => sent.Opcode));
        Assert.Equal(1, Assert.Single(Assert.IsType<QuestUpdatedRspMsg>(session.Sent.First().Message).Quests).Condition1);
    }
}
