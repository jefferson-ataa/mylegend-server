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

public class QuestAddHandlerTests
{
    [Fact]
    public async Task AFreshAccountCanOnlyAcceptTheFirstTutorialQuest()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);

        await HandleAsync(player, [10, 30, 187, 10]);

        Assert.Equal([10], player.Quests.All.Select(quest => quest.QuestId));
        Assert.True(player.Quests.IsDirty);

        var (opcode, message) = Assert.Single(session.Sent);
        var update = Assert.IsType<QuestUpdatedRspMsg>(message);

        Assert.Equal(Opcode.QuestUpdated, opcode);
        Assert.Equal([10], update.Quests.Select(quest => quest.TemplateId));
        Assert.Equal(255, update.StatesLength);
    }

    [Fact]
    public async Task TheServerRepeatsTheClientFilter()
    {
        var player = TestPlayers.Heroi(new RecordingSession());

        await HandleAsync(player, [10, 20, 30, 81, 82, 300, 400, 500, 80]);

        Assert.Equal([80, 30, 81, 500], player.Quests.All.Select(quest => quest.QuestId));
    }

    [Fact]
    public async Task AnExpiredQuestIsAcceptedWhenTheEndDateIsNotEnforced()
    {
        var player = TestPlayers.Heroi(new RecordingSession());
        var rules = TestRules.Default with
        {
            Quests = TestRules.Default.Quests with { EnforceEndDate = TestRules.Default.Quests.EnforceEndDate with { Value = false } },
        };

        await HandleAsync(player, [20], rules);

        Assert.NotNull(player.Quests.Find(20));
    }

    [Fact]
    public async Task NothingIsSentWhenNoQuestIsAccepted()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);

        await HandleAsync(player, [30, 999]);

        Assert.Empty(session.Sent);
        Assert.False(player.Quests.IsDirty);
    }

    private static async Task HandleAsync(GamePlayer player, int[] questIds, GameRules? rules = null)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new QuestAddHandler(
                TestTemplates.Catalog(),
                rules ?? TestRules.Default,
                TimeProvider.System,
                new QuestPackets(TimeProvider.System),
                NullLogger<QuestAddHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.QuestAdd), new QuestAddedMsg { QuestIds = questIds });
    }
}
