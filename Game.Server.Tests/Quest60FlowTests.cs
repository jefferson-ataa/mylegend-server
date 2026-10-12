using com.road.yishi.proto.quest;
using com.road.yishi.proto.worldmap;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class Quest60FlowTests
{
    [Fact]
    public async Task OccupyingTwoGoldMinesLetsTheTutorialHandInQuest60()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        player.Pawns.Recruit(101, 10101, 900, 1);
        player.Pawns.PutInArmy(101, 150);
        TestQuests.Accept(player, new PlayerQuests.Quest(60, 0, 0, 0, 0, 0, DateTime.UtcNow));

        await FinishAsync(player, 60);
        Assert.DoesNotContain(session.Sent, sent => sent.Opcode == Opcode.QuestFinished);

        await WinMineAsync(player, 16, 34);
        await WinMineAsync(player, 36, 34);
        Assert.Equal(2, player.Quests.Find(60)!.Condition1);

        session.Sent.Clear();
        await FinishAsync(player, 60);

        Assert.Equal(60, Assert.IsType<QuestFinishedRspMsg>(session.Sent.Single(sent => sent.Opcode == Opcode.QuestFinished).Message).TemplateId);
        Assert.Null(player.Quests.Find(60));
        Assert.True(player.Profile.HasFinishedQuest(60));
    }

    private static async Task WinMineAsync(GamePlayer player, int posX, int posY)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        var army = new ArmyPackets(TestTemplates.Catalog(), TestRules.Default);

        await new OuterCityAttackHandler(
                OuterCityLands.LoadDefault(),
                army,
                new BattlePackets(army, TestTemplates.Catalog(), TestRules.Default, TestCampaignNodes.Settings),
                TimeProvider.System,
                NullLogger<OuterCityAttackHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.OuterCityAttack), new MapPhysicAttackMsg { MapId = player.Castle.MapId, PosX = posX, PosY = posY });

        await TestCampaignNodes.Runner().FinishAsync(player, player.Battle.Current!, CancellationToken.None);
    }

    private static async Task FinishAsync(GamePlayer player, int questId)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new QuestFinishHandler(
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
            .HandleAsync(client, TestPacketHeader.For(Opcode.QuestFinish), new QuestFinishedReqMsg { TemplateId = questId });
    }
}
