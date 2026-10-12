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

public class RefiningSoulTests
{
    private static readonly DateTimeOffset Morning = new(2026, 10, 12, 13, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task FromLevelTwentyFourTheRefreshTellsTheSummoningsLeftForToday()
    {
        var (player, session) = Summoner(level: 24, point: 100);

        await RefreshAsync(player, new ManualClock(Morning));

        var lucky = Assert.IsType<PlayerRefiningSoulMsg>(Assert.Single(session.Sent).Message);

        Assert.Equal((0, 20, 0), (lucky.Count, lucky.remainCount, lucky.Soul));
    }

    [Fact]
    public async Task ASummoningGivesFiveHundredSpiritsPerLevelOfTheBarracksAndOfTheResidence()
    {
        var (player, session) = Summoner(level: 24, point: 100);
        var clock = new ManualClock(Morning);

        await SwapAsync(player, clock);

        var sent = session.Sent.ToList();
        var summoned = Assert.IsType<PlayerRefiningSoulMsg>(sent[0].Message);

        Assert.Equal([Opcode.RefiningSoulRefreshed, Opcode.PlayerInfo, Opcode.LeedUpdated, Opcode.ChatChannel], sent.Select(packet => packet.Opcode));
        Assert.Equal((1, 19, 1000), (summoned.Count, summoned.remainCount, summoned.Soul));
        Assert.Equal((98, 1000L), (player.Profile.Point, player.Profile.Strategy));
        Assert.Equal(1000L, Assert.IsType<PlayerMsg>(sent[1].Message).Strategy);

        session.Sent.Clear();
        await SwapAsync(player, clock);

        Assert.Equal((94, 2000L), (player.Profile.Point, player.Profile.Strategy));
    }

    [Theory]
    [InlineData(23, 100, 0)]
    [InlineData(24, 100, 20)]
    [InlineData(24, 1, 0)]
    public async Task BelowLevelTwentyFourAfterTheDailySummoningsOrWithoutDiamondsNothingHappens(int level, int point, int doneToday)
    {
        var (player, session) = Summoner(level, point, doneToday, Morning.LocalDateTime);

        await SwapAsync(player, new ManualClock(Morning));

        Assert.Empty(session.Sent);
        Assert.Equal((point, 0L), (player.Profile.Point, player.Profile.Strategy));
    }

    private static (GamePlayer Player, RecordingSession Session) Summoner(int level, int point, int doneToday = 0, DateTime refinedAt = default)
    {
        var session = new RecordingSession();
        var player = new GamePlayer(1);
        player.Add(new PlayerProfile("Heroi", 1, 2, 1, 2, level, 0, 0, point, 2, 30000, new byte[255], 0, refiningSoulCount: doneToday, refiningSoulAt: refinedAt));
        player.Add(new PlayerCastle(765959, "Heroi", 100000031, 26, 46, 0, 1, 1, 500, 0, 1000, 1000, Morning.UtcDateTime));
        player.Add(new PlayerBuildings([
            new PlayerBuildings.Building(5271, 40201, 0, 0),
            new PlayerBuildings.Building(5270, 120101, 900, 0),
        ]));
        player.Add(new PlayerBuildQueue([]));
        player.Add(new PlayerPawns([]));
        player.Add(new PlayerLeeds([]));
        player.Add(new PlayerQuests([]));
        player.Bind(session);
        player.LoginDataSent = true;

        return (TestQuests.Listened(player), session);
    }

    private static RefiningSoulPackets Packets(TimeProvider clock) => new(TestTemplates.Catalog(), TestRules.Default, clock);

    private static ValueTask RefreshAsync(GamePlayer player, TimeProvider clock)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return new RefiningSoulRefreshHandler(Packets(clock), NullLogger<RefiningSoulRefreshHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.RefiningSoulRefresh), new EmptyMessage());
    }

    private static ValueTask SwapAsync(GamePlayer player, TimeProvider clock)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return new RefiningSoulSwapHandler(
                TestTemplates.Catalog(),
                TestRules.Default,
                clock,
                Packets(clock),
                new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(clock), TestTemplates.Catalog(), clock),
                NullLogger<RefiningSoulSwapHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.RefiningSoulSwap), new EmptyMessage());
    }
}
