using com.road.yishi.proto.chat;
using com.road.yishi.proto.item;
using com.road.yishi.proto.quest;
using Game.Database.Users;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.Server.Tests.Integration;

public class QuestRewardIntegrationTests
{
    private const string PackNotice = "08071A1A4F627469646F3A205061636F746520646F204E762E2035207831";
    private const string CoatNotice = "08071A1C4F627469646F3A2043617361636F20646520426174616C6861207831";

    [SqlServerFact]
    public async Task TheTutorialQuestsGiveTheArcherItsPackAndItsCoatBeforeTheFinishedAnswer()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        var session = new RecordingSession();
        player.Bind(session);
        TestQuests.Accept(player, new PlayerQuests.Quest(45, 0, 0, 0, 0, 0, DateTime.UtcNow));
        TestQuests.Accept(player, new PlayerQuests.Quest(50, 0, 0, 0, 0, 0, DateTime.UtcNow));

        await FinishAsync(database, player, 45);
        await FinishAsync(database, player, 50);

        Assert.Equal([(2060201, 0), (1042002, 1)], player.Items.All.Select(item => (item.TemplateId, item.Pos)));
        Assert.All(player.Items.All, item => Assert.True(item.Bind));
        Assert.Equal(2, await database.WithDatabaseAsync(db => db.Items.CountAsync(item => item.PlayerId == playerId)));

        var sent = session.Sent.ToList();
        var finished = sent.Select((packet, index) => (packet, index)).Where(entry => entry.packet.Opcode == Opcode.QuestFinished).Select(entry => entry.index).ToList();

        Assert.Equal(2, finished.Count);
        Assert.All(finished, index => Assert.Equal([Opcode.QuestUpdated, Opcode.ItemMoved, Opcode.ChatNotice], sent[(index - 3)..index].Select(packet => packet.Opcode)));

        var coat = Assert.Single(Assert.IsType<ItemMovedListMsg>(sent[finished[1] - 2].Message).Moveds);

        Assert.Equal((1, 0, 1, 1042002, true, true), (coat.ChangeType, coat.ChangeObjId, coat.ChangePos, coat.Item.TemplateId, coat.Item.IsNew, coat.Item.Bind));
        Assert.Equal(PackNotice, Serialize(Assert.IsType<ChatChannelMsg>(sent[finished[0] - 1].Message)));
        Assert.Equal(CoatNotice, Serialize(Assert.IsType<ChatChannelMsg>(sent[finished[1] - 1].Message)));
    }

    private static async Task FinishAsync(TestUserDatabase database, GamePlayer player, int questId)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await using var scope = database.Services.CreateAsyncScope();
        var catalog = TestTemplates.Catalog(questGoods: TestTemplates.TutorialQuestGoods);
        var users = scope.ServiceProvider.GetRequiredService<UserDbContext>();

        await new QuestFinishHandler(
                catalog,
                TestRules.Default,
                TimeProvider.System,
                new QuestPackets(TimeProvider.System),
                new PlayerPackets(catalog),
                new BuildingCreator(users, catalog, TestRules.Default, TimeProvider.System, NullLogger<BuildingCreator>.Instance),
                new ItemCreator(users, TestRules.Default, new Random(0), NullLogger<ItemCreator>.Instance),
                new ItemPackets(TestRules.Default),
                new BuildQueuePackets(TimeProvider.System),
                TestQuests.Tracker(),
                NullLogger<QuestFinishHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.QuestFinish), new QuestFinishedReqMsg { TemplateId = questId });
    }

    private static string Serialize<TMessage>(TMessage message)
    {
        using var stream = new MemoryStream();
        Serializer.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }
}
