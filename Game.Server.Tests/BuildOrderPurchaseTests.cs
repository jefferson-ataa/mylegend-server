using System.Net;
using com.road.yishi.proto.building;
using com.road.yishi.proto.player;
using Game.Database.Users;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.Integration;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class BuildOrderPurchaseTests
{
    private static readonly DateTime Now = new(2026, 10, 12, 3, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(1, 1200, 5, 2, 3)]
    [InlineData(2, 1201, 5, 0, 4)]
    public async Task SpeedingUpCostsADiamondPerTenMinutesAndFreesTheQueue(int index, int remaining, int point, int giftTokenLeft, int pointLeft)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, orderBeginUtc: Now, orderNeedTime: remaining, point: point);
        player.LoginDataSent = true;

        await QuickAsync(player, index);

        Assert.Equal((giftTokenLeft, pointLeft), (player.Profile.GiftToken, player.Profile.Point));
        Assert.Equal(0, player.BuildQueue.All.Single().RemainingSeconds(Now));
        Assert.Equal([Opcode.BuildOrderQuickDone, Opcode.PlayerInfo, Opcode.LeedUpdated, Opcode.ChatChannel], session.Sent.Select(sent => sent.Opcode));
        Assert.Equal((1, 1, 0), (
            Assert.Single(Assert.IsType<OrderQuickRspMsg>(session.Sent.First().Message).OrderInfoes).OrderId,
            ((OrderQuickRspMsg)session.Sent.First().Message!).OrderInfoes[0].OrderType,
            ((OrderQuickRspMsg)session.Sent.First().Message!).OrderInfoes[0].RemainTime));
    }

    [Theory]
    [InlineData(0, 600, 10)]
    [InlineData(1, 1200, 1)]
    [InlineData(1, 0, 10)]
    public async Task FreeOrUnaffordableOrIdleQueuesAreNotSpedUp(int index, int remaining, int point)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, orderBeginUtc: Now, orderNeedTime: remaining, point: point);
        player.LoginDataSent = true;

        await QuickAsync(player, index);

        Assert.Empty(session.Sent);
        Assert.Equal(point, player.Profile.Point);
    }

    [SqlServerFact]
    public async Task ASecondBuildingQueueCostsAHundredDiamondsAndTheThirdIsRefused()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        await database.WithDatabaseAsync(db => db.Players.Where(row => row.Id == playerId).ExecuteUpdateAsync(row => row.SetProperty(player => player.Point, 250)));
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        var session = new RecordingSession();
        player.Bind(session);
        player.LoginDataSent = true;

        await BuyAsync(database, player);
        await BuyAsync(database, player);

        Assert.Equal(150, player.Profile.Point);
        Assert.Equal([1, 2], player.BuildQueue.All.Where(order => order.OrderType == 1).Select(order => order.OrderId).Order());
        Assert.Equal([Opcode.BuildOrderAdded, Opcode.PlayerInfo, Opcode.LeedUpdated, Opcode.ChatChannel], session.Sent.Select(sent => sent.Opcode));
        Assert.Equal((2, 1, 0), (
            Assert.IsType<OrderInfoMsg>(session.Sent.First().Message).OrderId,
            ((OrderInfoMsg)session.Sent.First().Message!).OrderType,
            ((OrderInfoMsg)session.Sent.First().Message!).RemainTime));
        Assert.Equal(2, await database.WithDatabaseAsync(db => db.BuildOrders.CountAsync(order => order.PlayerId == playerId)));
    }

    private static ValueTask QuickAsync(GamePlayer player, int index)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return new BuildOrderQuickHandler(TestRules.Default, LoginPackets(), new ManualClock(Now), NullLogger<BuildOrderQuickHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.BuildOrderQuick), new BuildingReqMsg { OrderId = 1, Index = index });
    }

    private static async Task BuyAsync(TestUserDatabase database, GamePlayer player)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        await using var scope = database.Services.CreateAsyncScope();

        await new BuildOrderAddHandler(scope.ServiceProvider.GetRequiredService<UserDbContext>(), TestRules.Default, LoginPackets(), TimeProvider.System, NullLogger<BuildOrderAddHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.BuildOrderAdd), new PayTypeMsg { PayType = 1 });
    }

    private static LoginPackets LoginPackets() =>
        new(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(TimeProvider.System), TestTemplates.Catalog(), TimeProvider.System);
}
