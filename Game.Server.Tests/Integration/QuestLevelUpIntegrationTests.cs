using com.road.yishi.proto.building;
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

namespace Game.Server.Tests.Integration;

public class QuestLevelUpIntegrationTests
{
    [SqlServerFact]
    public async Task AQuestRewardThatReachesLevelNineBuildsTheDepotRightAway()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        var session = new RecordingSession();
        player.Bind(session);
        TestQuests.Accept(player, new PlayerQuests.Quest(600, 0, 0, 0, 0, 0, DateTime.UtcNow));

        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await using (var scope = database.Services.CreateAsyncScope())
        {
            var catalog = TestTemplates.Catalog();

            await new QuestFinishHandler(
                    catalog,
                    TestRules.Default,
                    TimeProvider.System,
                    new QuestPackets(TimeProvider.System),
                    new PlayerPackets(catalog),
                    new BuildingCreator(scope.ServiceProvider.GetRequiredService<UserDbContext>(), catalog, TestRules.Default, TimeProvider.System, NullLogger<BuildingCreator>.Instance),
                    new ItemCreator(scope.ServiceProvider.GetRequiredService<UserDbContext>(), TestRules.Default, new Random(0), NullLogger<ItemCreator>.Instance),
                    new ItemPackets(TestRules.Default),
                    new BuildQueuePackets(TimeProvider.System),
                    TestQuests.Tracker(),
                    NullLogger<QuestFinishHandler>.Instance)
                .HandleAsync(client, TestPacketHeader.For(Opcode.QuestFinish), new QuestFinishedReqMsg { TemplateId = 600 });
        }

        Assert.Equal((9, 1166), (player.Profile.Grades, player.Profile.Gp));
        Assert.Equal([Opcode.QuestUpdated, Opcode.QuestFinished, Opcode.PlayerInfo, Opcode.BuildingInfoList], session.Sent.Select(sent => sent.Opcode));

        var depot = Assert.Single(Assert.IsType<BuildingInfoListMsg>(session.Sent.Last().Message).Buildings);

        Assert.Equal((30101, 301), (depot.TemplateId, depot.SonType));
        Assert.True(player.Buildings.Has((int)BuildingType.Depot, 0));
        Assert.True(await database.WithDatabaseAsync(db => db.Buildings.AnyAsync(building => building.Castle.PlayerId == playerId && building.TemplateId == 30101)));
    }
}
