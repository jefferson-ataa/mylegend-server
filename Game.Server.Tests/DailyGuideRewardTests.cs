using System.Net;
using com.road.yishi.proto.item;
using com.road.yishi.proto.leed;
using Game.Database.Users;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.Integration;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class DailyGuideRewardTests
{
    [Theory]
    [InlineData(1, new[] { LeedType.DailyLogin })]
    [InlineData(0, new[] { LeedType.DailyLogin, LeedType.SingleCampaign })]
    [InlineData(5, new[] { LeedType.DailyLogin, LeedType.SingleCampaign })]
    [InlineData(3, new[] { LeedType.DailyLogin, LeedType.SingleCampaign, LeedType.SpendDiamonds })]
    public async Task ABoxBelowItsPointsOrOutsideTheFourIsNotOpened(int site, LeedType[] done)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        var guide = TestDailyGuide.Create();

        foreach (var type in done)
        {
            guide.Count(player, type, send: false);
        }

        await OpenAsync(player, site, TestServices.OfflineItemCreator());

        Assert.Empty(session.Sent);
        Assert.Equal(0, player.Profile.LeedProcess);
    }

    [SqlServerFact]
    public async Task TheFirstBoxGivesItsItemsOnceADayAndTheBitShowsInTheGuide()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        var session = new RecordingSession();
        player.Bind(session);
        var guide = TestDailyGuide.Create();
        guide.Count(player, LeedType.DailyLogin, send: false);
        guide.Count(player, LeedType.SingleCampaign, send: false);

        await using (var scope = database.Services.CreateAsyncScope())
        {
            await OpenAsync(player, 1, scope.ServiceProvider.GetRequiredService<ItemCreator>());
            await OpenAsync(player, 1, scope.ServiceProvider.GetRequiredService<ItemCreator>());
        }

        Assert.Equal([Opcode.ItemMoved, Opcode.LeedRewarded], session.Sent.Select(sent => sent.Opcode));

        var item = Assert.Single(Assert.IsType<ItemMovedListMsg>(session.Sent.First().Message).Moveds).Item;
        var rewarded = Assert.IsType<LeedFinishedRspMsg>(session.Sent.Last().Message);

        Assert.Equal((2031002, 5, true), (item.TemplateId, item.Count, item.Bind));
        Assert.Equal((true, 1, 2), (rewarded.Result, rewarded.Site, rewarded.leedProcess));
        Assert.Equal(2, TestDailyGuide.Packets().All(player).leedProcess);
        Assert.Equal(1, await database.WithDatabaseAsync(db => db.Items.CountAsync(row => row.PlayerId == playerId && row.TemplateId == 2031002)));
    }

    private static ValueTask OpenAsync(GamePlayer player, int site, ItemCreator creator)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return new LeedRewardHandler(
                TestTemplates.Catalog(),
                TestRules.Default,
                TimeProvider.System,
                TestDailyGuide.Packets(),
                creator,
                new ItemPackets(TestRules.Default),
                new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(TimeProvider.System), TestTemplates.Catalog(), TimeProvider.System),
                NullLogger<LeedRewardHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.LeedReward), new LeedFinishedReqMsg { Site = site });
    }
}
