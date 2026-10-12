using com.road.yishi.proto.item;
using Game.Database.Templates.Entities;
using com.road.yishi.proto.castle;
using com.road.yishi.proto.player;
using com.road.yishi.proto.quest;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class QuestFinishHandlerTests
{
    [Fact]
    public async Task TheFirstTutorialQuestWaitsForTheTutorialStepAndThenSetsItsBit()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        Accept(player, 10);
        player.Profile.SetNoviceProcess(11000);

        await HandleAsync(player, 10);

        Assert.Empty(session.Sent);
        Assert.NotNull(player.Quests.Find(10));

        player.Profile.SetNoviceProcess(12000);

        await HandleAsync(player, 10);

        Assert.True(player.Profile.HasFinishedQuest(10));
        Assert.Null(player.Quests.Find(10));
        Assert.Equal([Opcode.QuestUpdated, Opcode.QuestFinished, Opcode.PlayerInfo], session.Sent.Select(sent => sent.Opcode));
        Assert.Equal((1, 1000), (player.Profile.Grades, player.Profile.Gp));

        var update = Assert.IsType<QuestUpdatedRspMsg>(session.Sent.First().Message);

        Assert.Empty(update.Quests);
        Assert.Equal(0x02, update.States[1]);
        Assert.Equal(10, Assert.IsType<QuestFinishedRspMsg>(session.Sent.ElementAt(1).Message).TemplateId);
        Assert.Equal(1000, Assert.IsType<PlayerMsg>(session.Sent.Last().Message).Gp);
    }

    [Theory]
    [InlineData(true, 10000)]
    [InlineData(false, 11000)]
    public async Task TheGoldRewardStopsAtTheGoldLimitWhenTheRulesSaySo(bool capped, int gold)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        Accept(player, 30);

        await HandleAsync(player, 30, TestRules.Default with
        {
            Quests = TestRules.Default.Quests with { RewardGoldCappedByMax = TestRules.Default.Quests.RewardGoldCappedByMax with { Value = capped } },
        });

        Assert.Equal((gold, 1050), (player.Castle.Gold, player.Castle.Crystals));
        Assert.Equal([Opcode.CastleUpdate, Opcode.QuestUpdated, Opcode.QuestFinished, Opcode.PlayerInfo], session.Sent.Select(sent => sent.Opcode));
        Assert.Equal(gold, Assert.IsType<CastleYieldMsg>(session.Sent.First().Message).GoldTotalCount);
    }

    [Theory]
    [InlineData(199, false)]
    [InlineData(200, true)]
    public async Task ACountedConditionComesFromTheStoredValue(int count, bool finished)
    {
        var player = TestPlayers.Heroi(new RecordingSession());
        TestQuests.Accept(player, new PlayerQuests.Quest(40, 0, count, 0, 0, 0, DateTime.UtcNow));

        await HandleAsync(player, 40);

        Assert.Equal(finished, player.Profile.HasFinishedQuest(40));
    }

    [Theory]
    [InlineData(81)]
    [InlineData(82)]
    [InlineData(187)]
    [InlineData(999)]
    public async Task RefusesAnUnmetBuildingAClientOnlyConditionNoConditionsOrAQuestNotAccepted(int questId)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);

        if (questId != 999)
        {
            Accept(player, questId);
        }

        await HandleAsync(player, questId);

        Assert.Empty(session.Sent);
        Assert.False(player.Profile.HasFinishedQuest(questId));
    }

    [Fact]
    public async Task AConditionTypeTheClientDoesNotCheckCountsAsMet()
    {
        var player = TestPlayers.Heroi(new RecordingSession());
        Accept(player, 500);

        await HandleAsync(player, 500);

        Assert.True(player.Profile.HasFinishedQuest(500));
    }

    [Fact]
    public async Task AQuestWhoseItemsDoNotFitInTheBagIsNotFinished()
    {
        var session = new RecordingSession();
        var fullBag = Enumerable.Range(0, 42).Select(pos => new PlayerItems.Item(pos + 1, 2060201, 1, 0, pos, 1, true, 0));
        var player = TestPlayers.Heroi(session, items: fullBag);
        Accept(player, 50);

        await HandleAsync(player, 50, questGoods: TestTemplates.TutorialQuestGoods);

        Assert.False(player.Profile.HasFinishedQuest(50));
        Assert.NotNull(player.Quests.Find(50));
        Assert.Empty(session.Sent);
    }

    [Fact]
    public async Task AQuestThatAsksForItemsTakesThemFromTheBag()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, items:
        [
            new PlayerItems.Item(1, 2100001, 1, 0, 0, 5, true, 0),
            new PlayerItems.Item(2, 1012002, 1, 0, 1, 1, true, 70202),
            new PlayerItems.Item(3, 2100001, 1, 0, 2, 4, true, 0),
        ]);
        Accept(player, 82);

        await HandleAsync(player, 82);

        Assert.True(player.Profile.HasFinishedQuest(82));
        Assert.Equal([(2, 1012002, 1), (3, 2100001, 1)], player.Items.All.Select(item => (item.Id, item.TemplateId, item.Count)));

        var taken = Assert.IsType<ItemMovedListMsg>(session.Sent.Single(sent => sent.Opcode == Opcode.ItemMoved).Message);

        Assert.Equal([(0, (int?)null), (2, (int?)1)], taken.Moveds.Select(moved => (moved.ChangePos, moved.Item?.Count)));
        var opcodes = session.Sent.Select(sent => sent.Opcode).ToList();

        Assert.True(opcodes.IndexOf(Opcode.ItemMoved) < opcodes.IndexOf(Opcode.QuestFinished));
    }

    [Fact]
    public async Task WithTooFewItemsTheQuestIsNotFinishedAndTheBagIsUntouched()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, items: [new PlayerItems.Item(1, 2100001, 1, 0, 0, 7, true, 0)]);
        Accept(player, 82);

        await HandleAsync(player, 82);

        Assert.False(player.Profile.HasFinishedQuest(82));
        Assert.Equal(7, Assert.Single(player.Items.All).Count);
        Assert.Empty(session.Sent);
    }

    private static void Accept(GamePlayer player, int questId) =>
        TestQuests.Accept(player, new PlayerQuests.Quest(questId, 0, 0, 0, 0, 0, DateTime.UtcNow));

    private static async Task HandleAsync(GamePlayer player, int questId, GameRules? rules = null, IEnumerable<QuestGoods>? questGoods = null)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new QuestFinishHandler(
                TestTemplates.Catalog(questGoods: questGoods),
                rules ?? TestRules.Default,
                TimeProvider.System,
                new QuestPackets(TimeProvider.System),
                new PlayerPackets(TestTemplates.Catalog()),
                TestServices.OfflineBuildingCreator(),
                TestServices.OfflineItemCreator(),
                new ItemPackets(TestRules.Default),
                new BuildQueuePackets(TimeProvider.System),
                TestQuests.Tracker(),
                NullLogger<QuestFinishHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.QuestFinish), new QuestFinishedReqMsg { TemplateId = questId });
    }
}
