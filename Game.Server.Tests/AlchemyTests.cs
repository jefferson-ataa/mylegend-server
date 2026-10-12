using System.Net;
using com.road.yishi.proto.lucky;
using com.road.yishi.proto.player;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class AlchemyTests
{
    private static readonly DateTimeOffset Morning = new(2026, 10, 12, 13, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task FromLevelFourteenTheRefreshTellsTheAlchemiesLeftForToday()
    {
        var (player, session) = Alchemist(level: 14, point: 100);

        await RefreshAsync(player, new ManualClock(Morning));

        var (opcode, message) = Assert.Single(session.Sent);
        var lucky = Assert.IsType<PlayerLuckyMsg>(message);

        Assert.Equal(Opcode.LuckyRefreshed, opcode);
        Assert.Equal((0, 20, 0), (lucky.luckyCount, lucky.remainCount, lucky.Gold));
    }

    [Fact]
    public async Task AnAlchemyTurnsDiamondsIntoTenTimesTheTownHallAndFiveTimesTheRefinery()
    {
        var (player, session) = Alchemist(level: 14, point: 100);
        var clock = new ManualClock(Morning);

        await SwapAsync(player, clock);

        var sent = session.Sent.ToList();
        var lucky = Assert.IsType<PlayerLuckyMsg>(sent[0].Message);

        Assert.Equal([Opcode.LuckyRefreshed, Opcode.CastleUpdate, Opcode.PlayerInfo, Opcode.LeedUpdated, Opcode.ChatChannel], sent.Select(packet => packet.Opcode));
        Assert.Equal((1, 19, 440 * 10 + 140 * 5), (lucky.luckyCount, lucky.remainCount, lucky.Gold));
        Assert.Equal(1000 + 5100, player.Castle.Gold);
        Assert.Equal(98, player.Profile.Point);
        Assert.Equal(98, Assert.IsType<PlayerMsg>(sent[2].Message).Point);

        session.Sent.Clear();
        await SwapAsync(player, clock);

        Assert.Equal(94, player.Profile.Point);
        Assert.Equal(2, Assert.IsType<PlayerLuckyMsg>(session.Sent.First().Message).luckyCount);
    }

    [Theory]
    [InlineData(13, 100, 0)]
    [InlineData(14, 100, 20)]
    [InlineData(14, 39, 19)]
    public async Task BelowLevelFourteenAfterTheDailyAlchemiesOrWithoutDiamondsNothingHappens(int level, int point, int doneToday)
    {
        var (player, session) = Alchemist(level, point, doneToday, Morning.LocalDateTime);

        await SwapAsync(player, new ManualClock(Morning));

        Assert.Empty(session.Sent);
        Assert.Equal((1000, point), (player.Castle.Gold, player.Profile.Point));
    }

    [Fact]
    public async Task TheTwentiethAlchemyCostsFortyAndTheyComeBackAfterFiveInTheMorning()
    {
        var (player, session) = Alchemist(level: 14, point: 40, doneToday: 19, alchemyAt: Morning.LocalDateTime);
        var clock = new ManualClock(Morning);

        await SwapAsync(player, clock);

        Assert.Equal(0, player.Profile.Point);
        Assert.Equal(0, Assert.IsType<PlayerLuckyMsg>(session.Sent.First().Message).remainCount);

        session.Sent.Clear();
        clock.Advance(TimeSpan.FromDays(1));
        await RefreshAsync(player, clock);

        Assert.Equal((0, 20), (Assert.IsType<PlayerLuckyMsg>(session.Sent.Single().Message).luckyCount, ((PlayerLuckyMsg)session.Sent.Single().Message!).remainCount));
    }

    private static (GamePlayer Player, RecordingSession Session) Alchemist(int level, int point, int doneToday = 0, DateTime alchemyAt = default)
    {
        var session = new RecordingSession();
        var player = new GamePlayer(1);
        player.Add(new PlayerProfile("Heroi", 1, 2, 1, 2, level, 0, 0, point, 2, 30000, new byte[255], 0, alchemyCount: doneToday, alchemyAt: alchemyAt));
        player.Add(new PlayerCastle(765959, "Heroi", 100000031, 26, 46, 0, 1, 1, 500, 0, 1000, 1000, Morning.UtcDateTime));
        player.Add(new PlayerBuildings([
            new PlayerBuildings.Building(5269, 90103, 0, 5),
            new PlayerBuildings.Building(5300, 10101, 0, 0),
        ]));
        player.Add(new PlayerBuildQueue([]));
        player.Add(new PlayerPawns([]));
        player.Add(new PlayerLeeds([]));
        player.Add(new PlayerQuests([]));
        player.Bind(session);
        player.LoginDataSent = true;

        return (TestQuests.Listened(player), session);
    }

    private static ValueTask RefreshAsync(GamePlayer player, TimeProvider clock)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return new LuckyRefreshHandler(TestRules.Default, new AlchemyPackets(TestRules.Default, clock), NullLogger<LuckyRefreshHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.LuckyRefresh), new EmptyMessage());
    }

    private static ValueTask SwapAsync(GamePlayer player, TimeProvider clock)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return new LuckySwapHandler(
                TestTemplates.Catalog(),
                TestRules.Default,
                clock,
                new AlchemyPackets(TestRules.Default, clock),
                new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(clock), TestTemplates.Catalog(), clock),
                NullLogger<LuckySwapHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.LuckySwap), new EmptyMessage());
    }
}
