using com.road.yishi.proto.simple;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class TaxCollectTests
{
    private static readonly DateTimeOffset Morning = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ATaxCollectionGivesSixTimesTheTownHallAndThreeTimesTheRefineryAndBusiesTheAlchemyQueue()
    {
        var (player, session) = Mayor(level: 14, used: 0, gold: 1000);
        var clock = new ManualClock(Morning);

        await CollectAsync(player, clock);

        var sent = session.Sent.ToList();

        Assert.Equal([Opcode.TaxCollected, Opcode.BuildingOrderInfo, Opcode.CastleUpdate], sent.Select(packet => packet.Opcode));
        Assert.Equal((1, 5), (Assert.IsType<GoldImposeMsg>(sent[0].Message).LeftImpose, ((GoldImposeMsg)sent[0].Message!).MaxImpose));
        Assert.Equal(1000 + 440 * 6 + 140 * 3, player.Castle.Gold);
        Assert.Equal(1, player.Buildings.All.Single(building => building.SonType == 901).Property1);
        Assert.Equal(600, player.BuildQueue.All.Single(order => order.OrderType == 3).RemainingSeconds(Morning.UtcDateTime));

        session.Sent.Clear();
        await CollectAsync(player, clock);

        Assert.Empty(session.Sent);
    }

    [Theory]
    [InlineData(13, 0)]
    [InlineData(14, 5)]
    public async Task BelowLevelFourteenOrAfterFiveCollectionsNothingHappens(int level, int used)
    {
        var (player, session) = Mayor(level, used, gold: 1000, taxedAt: Morning.LocalDateTime);

        await CollectAsync(player, new ManualClock(Morning));

        Assert.Empty(session.Sent);
        Assert.Equal(1000, player.Castle.Gold);
    }

    [Fact]
    public async Task TheCollectionsComeBackAfterFiveInTheMorning()
    {
        var (player, session) = Mayor(level: 14, used: 5, gold: 1000, taxedAt: Morning.LocalDateTime.AddDays(-1));

        await CollectAsync(player, new ManualClock(Morning));

        Assert.Equal(1, Assert.IsType<GoldImposeMsg>(session.Sent.First().Message).LeftImpose);
    }

    private static (GamePlayer Player, RecordingSession Session) Mayor(int level, int used, int gold, DateTime taxedAt = default)
    {
        var session = new RecordingSession();
        var player = new GamePlayer(1);
        player.Add(new PlayerProfile("Heroi", 1, 2, 1, 2, level, 0, 0, 0, 2, 30000, new byte[255], 0, taxedAt: taxedAt));
        player.Add(new PlayerCastle(765959, "Heroi", 100000031, 26, 46, 0, 1, 1, 500, 0, gold, 1000, Morning.UtcDateTime));
        player.Add(new PlayerBuildings([
            new PlayerBuildings.Building(5269, 90103, used, 5),
            new PlayerBuildings.Building(5300, 10101, 0, 0),
        ]));
        player.Add(new PlayerBuildQueue([
            new PlayerBuildQueue.Order(1, 1, (int)BuildOrderType.Building, Morning.UtcDateTime, 0),
            new PlayerBuildQueue.Order(3, 3, (int)BuildOrderType.Alchemy, Morning.UtcDateTime.AddHours(-1), 0),
        ]));
        player.Add(new PlayerPawns([]));
        player.Bind(session);

        return (player, session);
    }

    private static ValueTask CollectAsync(GamePlayer player, TimeProvider clock)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return new TaxCollectHandler(TestTemplates.Catalog(), TestRules.Default, clock, NullLogger<TaxCollectHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.TaxCollect), new EmptyMessage());
    }
}
