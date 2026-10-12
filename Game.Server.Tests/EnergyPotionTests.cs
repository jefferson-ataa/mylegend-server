using System.Net;
using com.road.yishi.proto.item;
using com.road.yishi.proto.player;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class EnergyPotionTests
{
    [Fact]
    public async Task TwoBasicPotionsGiveTwentyEnergyAndLeaveTheRestOfTheStack()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, weary: 100, items: [new PlayerItems.Item(1, 2030501, 1, 0, 0, 5, true, 0)]);

        await UseAsync(player, count: 2);

        Assert.Equal((120, 20), (player.Profile.Weary, player.Profile.WearyLimit));
        Assert.Equal(3, Assert.Single(player.Items.All).Count);
        Assert.Equal([Opcode.ItemMoved, Opcode.PlayerInfo], session.Sent.Select(sent => sent.Opcode));
        Assert.Equal(3, Assert.Single(Assert.IsType<ItemMovedListMsg>(session.Sent.First().Message).Moveds).Item.Count);
        Assert.Equal((120, 20), (Assert.IsType<PlayerMsg>(session.Sent.Last().Message).Weary, ((PlayerMsg)session.Sent.Last().Message!).WearyLimit));
    }

    [Fact]
    public async Task APotionStopsAtTwoHundredAndIsUsedUp()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, weary: 195, items: [new PlayerItems.Item(1, 2030503, 1, 0, 0, 1, true, 0)]);

        await UseAsync(player, count: 1);

        Assert.Equal((200, 5), (player.Profile.Weary, player.Profile.WearyLimit));
        Assert.Empty(player.Items.All);
        Assert.Null(Assert.Single(Assert.IsType<ItemMovedListMsg>(session.Sent.First().Message).Moveds).Item);
    }

    [Fact]
    public async Task AtTwoHundredThePotionIsNotUsed()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, weary: 200, items: [new PlayerItems.Item(1, 2030501, 1, 0, 0, 1, true, 0)]);

        await UseAsync(player, count: 1);

        Assert.Empty(session.Sent);
        Assert.Single(player.Items.All);
    }

    [Fact]
    public void PotionsGiveAtMostThreeHundredUntilTheNextRecharge()
    {
        var profile = new PlayerProfile("Heroi", 1, 2, 1, 2, 7, 0, 0, 0, 2, 25500, new byte[255], 0, weary: 0, wearyRechargedAt: new DateTime(2026, 10, 12, 6, 0, 0));

        Assert.Equal(200, profile.DrinkWeary(250, 200, 300));
        Assert.True(profile.SpendWeary(150));
        Assert.Equal(100, profile.DrinkWeary(150, 200, 300));
        Assert.Equal(0, profile.DrinkWeary(50, 200, 300));
        Assert.Equal((150, 300), (profile.Weary, profile.WearyLimit));

        profile.RechargeWeary(new DateTime(2026, 10, 13, 5, 0, 0), 5, 100, 200);

        Assert.Equal((200, 0), (profile.Weary, profile.WearyLimit));
    }

    private static ValueTask UseAsync(GamePlayer player, int count)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        var templates = TestTemplates.Catalog();

        return new ItemUseHandler(
                templates,
                TestRules.Default,
                TimeProvider.System,
                TestServices.OfflineItemCreator(),
                new ItemPackets(TestRules.Default),
                new ArmyPackets(templates, TestRules.Default),
                new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(TimeProvider.System), templates, TimeProvider.System),
                NullLogger<ItemUseHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.ItemUse), new ItemUseMsg { Pos = 0, Count = count, BagType = 1 });
    }
}
