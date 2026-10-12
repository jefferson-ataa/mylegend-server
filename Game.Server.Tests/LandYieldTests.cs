using com.road.yishi.proto.castle;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;

namespace Game.Server.Tests;

public class LandYieldTests
{
    private static readonly DateTime Occupied = new(2026, 10, 12, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(13, 600, 12)]
    [InlineData(25, 1200, 24)]
    public void EachFullCycleOfTheLandYieldsItsGold(int hours, int gold, int advancedHours)
    {
        var lands = new PlayerLands([new PlayerLands.Land(853876, Occupied, Occupied)]);

        var collected = lands.CollectYields(Occupied.AddHours(hours), _ => (43200, 600));

        Assert.Equal(gold, collected);
        Assert.Equal(Occupied.AddHours(advancedHours), lands.All.Single().YieldedAt);
        Assert.Equal(gold > 0, lands.IsDirty);
    }

    [Fact]
    public async Task TheCastleUpdateCreditsTheMinesAndRefreshesTheirList()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, gold: 1000);
        player.Lands.Occupy(853877, Occupied);
        var clock = new ManualClock(new DateTimeOffset(Occupied.AddHours(13)));

        await HandleAsync(player, clock, TestRules.Default);

        Assert.Equal([Opcode.CastleUpdate, Opcode.CastleLands], session.Sent.Select(sent => sent.Opcode));
        Assert.True(player.Castle.Gold >= 1760);
        Assert.Equal(Occupied.AddHours(12), player.Lands.All.Single().YieldedAt);
        Assert.Single(Assert.IsType<CastleYieldMsg>(session.Sent.Last().Message).WildYields);
    }

    [Fact]
    public async Task WithTheRuleOffTheMinesYieldNothing()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, gold: 1000);
        player.Lands.Occupy(853877, Occupied);
        var rules = TestRules.Default with { OuterCity = TestRules.Default.OuterCity with { LandsYieldGold = TestRules.Default.OuterCity.LandsYieldGold with { Value = false } } };

        await HandleAsync(player, new ManualClock(new DateTimeOffset(Occupied.AddHours(13))), rules);

        Assert.Equal([Opcode.CastleUpdate], session.Sent.Select(sent => sent.Opcode));
        Assert.Equal(Occupied, player.Lands.All.Single().YieldedAt);
    }

    private static async Task HandleAsync(GamePlayer player, TimeProvider clock, GameRules rules)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new CastleUpdateHandler(TestTemplates.Catalog(), rules, OuterCityLands.LoadDefault(), clock)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CastleUpdateReq), new EmptyMessage());
    }
}
