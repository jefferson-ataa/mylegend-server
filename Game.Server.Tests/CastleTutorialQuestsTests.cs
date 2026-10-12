using com.road.yishi.proto.quest;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class CastleTutorialQuestsTests
{
    [Fact]
    public async Task QuestsFiftyAndFiftyOneAreAcceptedAndDeliveredInTheTutorialOrder()
    {
        var player = PastTheTrainingCampaign(townHallTemplateId: 90103);

        await AcceptAsync(player, 50, 51);

        Assert.Equal([80, 50], player.Quests.All.Select(quest => quest.QuestId));

        await FinishAsync(player, 50);
        await AcceptAsync(player, 51);
        await FinishAsync(player, 51);

        Assert.True(player.Profile.HasFinishedQuest(50));
        Assert.True(player.Profile.HasFinishedQuest(51));
        Assert.Equal([80], player.Quests.All.Select(quest => quest.QuestId));
        Assert.Equal((7, 966 + 4000 + 3000), (player.Profile.Grades, player.Profile.Gp));
    }

    [Fact]
    public async Task QuestFiftyOneWaitsForTheTownHallLevelTwo()
    {
        var player = PastTheTrainingCampaign(townHallTemplateId: 90101);
        player.Profile.FinishQuest(50);

        await AcceptAsync(player, 51);
        await FinishAsync(player, 51);

        Assert.False(player.Profile.HasFinishedQuest(51));

        var townHall = player.Buildings.All.Single(building => building.TemplateId == 90101);
        player.Buildings.Replace(townHall with { TemplateId = 90102 });

        await FinishAsync(player, 51);

        Assert.True(player.Profile.HasFinishedQuest(51));
    }

    private static GamePlayer PastTheTrainingCampaign(int townHallTemplateId)
    {
        var player = TestPlayers.Heroi(new RecordingSession());

        foreach (var questId in new[] { 30, 40, 45 })
        {
            player.Profile.FinishQuest(questId);
        }

        player.Profile.SetNoviceProcess(20000);

        var townHall = player.Buildings.All.Single(building => building.TemplateId == 90103);
        player.Buildings.Replace(townHall with { TemplateId = townHallTemplateId });

        return player;
    }

    private static Task AcceptAsync(GamePlayer player, params int[] questIds) =>
        new QuestAddHandler(TestTemplates.Catalog(), TestRules.Default, TimeProvider.System, new QuestPackets(TimeProvider.System), TestCampaignNodes.Scripts, TestQuests.Tracker(), TestCampaignNodes.ScriptPackets(), NullLogger<QuestAddHandler>.Instance)
            .HandleAsync(Client(player), TestPacketHeader.For(Opcode.QuestAdd), new QuestAddedMsg { QuestIds = questIds })
            .AsTask();

    private static Task FinishAsync(GamePlayer player, int questId) =>
        new QuestFinishHandler(
                TestTemplates.Catalog(),
                TestRules.Default,
                TimeProvider.System,
                new QuestPackets(TimeProvider.System),
                new PlayerPackets(TestTemplates.Catalog()),
                TestServices.OfflineBuildingCreator(),
                TestServices.OfflineItemCreator(),
                new ItemPackets(TestRules.Default),
                new BuildQueuePackets(TimeProvider.System),
                TestQuests.Tracker(),
                NullLogger<QuestFinishHandler>.Instance)
            .HandleAsync(Client(player), TestPacketHeader.For(Opcode.QuestFinish), new QuestFinishedReqMsg { TemplateId = questId })
            .AsTask();

    private static GameClient Client(GamePlayer player)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return client;
    }
}
