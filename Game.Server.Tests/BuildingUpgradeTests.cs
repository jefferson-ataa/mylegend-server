using com.road.yishi.proto.building;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.Server.Tests;

public class BuildingUpgradeTests
{
    private static readonly DateTime CaptureTime = new(2026, 9, 20, 19, 32, 55, DateTimeKind.Utc);

    [Fact]
    public async Task UpgradingTheTownHallAnswersByteForByteLikeTheOriginalServer()
    {
        var session = new RecordingSession();
        var clock = new ManualClock(CaptureTime);
        var player = CapturePlayer(session, grades: 5, gold: 4848, townHall: 90102);

        clock.Advance(TimeSpan.FromSeconds(18));
        await UpgradeAsync(clock, player, 5269);

        Assert.Equal(
            [
                (Opcode.CastleUpdate, "08980230C52338904E400048840758E807"),
                (Opcode.CastleUpdate, "08B80330C52338904E400048840758E807"),
                (Opcode.BuildingOrderInfo, "08011001180F"),
                (Opcode.BuildingInfoList, "08011211089F0210952930F7BF0538850740004805"),
            ],
            session.Sent.Select(sent => (sent.Opcode, Hex(sent.Message!))));

        Assert.Equal(90103, player.Buildings.Find(5269)!.TemplateId);
        Assert.Equal((CaptureTime.AddSeconds(18), 15), (player.BuildQueue.All[0].BeginTime, player.BuildQueue.All[0].NeedTime));
        Assert.Equal(4549, player.Castle.Gold);
    }

    [Fact]
    public async Task TheQueueIsFreeAgainOnceTheUpgradeTimeHasPassed()
    {
        var clock = new ManualClock(CaptureTime);
        var player = CapturePlayer(new RecordingSession(), grades: 7, gold: 10000, townHall: 90102);

        await UpgradeAsync(clock, player, 5269);
        clock.Advance(TimeSpan.FromSeconds(14));
        await UpgradeAsync(clock, player, 5269);

        Assert.Equal(90103, player.Buildings.Find(5269)!.TemplateId);

        clock.Advance(TimeSpan.FromSeconds(1));
        await UpgradeAsync(clock, player, 5269);

        Assert.Equal(90104, player.Buildings.Find(5269)!.TemplateId);
    }

    [Theory]
    [InlineData(3, 4848, 90103, 5269)]
    [InlineData(7, 4848, 90101, 5271)]
    [InlineData(7, 299, 90102, 5269)]
    [InlineData(7, 4848, 90102, 9999)]
    [InlineData(7, 4848, 90102, 5270)]
    public async Task RefusedUpgradesSendNothingAndLeaveTheBuildingsAndTheQueueUntouched(
        int grades,
        int gold,
        int townHall,
        int buildingId)
    {
        var session = new RecordingSession();
        var player = CapturePlayer(session, grades, gold, townHall);
        var buildings = player.Buildings.All.ToArray();
        var orders = player.BuildQueue.All.ToArray();

        await UpgradeAsync(new ManualClock(CaptureTime), player, buildingId);

        Assert.Empty(session.Sent);
        Assert.Equal(buildings, player.Buildings.All);
        Assert.Equal(orders, player.BuildQueue.All);
        Assert.False(player.Buildings.IsDirty);
        Assert.False(player.BuildQueue.IsDirty);
    }

    [Fact]
    public async Task ABarracksUpgradeNeedsTheTownHallAtTheSameLevel()
    {
        var player = CapturePlayer(new RecordingSession(), grades: 7, gold: 4848, townHall: 90102);

        await UpgradeAsync(new ManualClock(CaptureTime), player, 5271);

        Assert.Equal(40202, player.Buildings.Find(5271)!.TemplateId);
        Assert.Equal(4848 - 130, player.Castle.Gold);
    }

    [Fact]
    public async Task ATechnologyUsesTheTechnologyQueueAndCrystals()
    {
        var player = CapturePlayer(new RecordingSession(), grades: 18, gold: 4848, townHall: 90103);
        player.Buildings.Add(new PlayerBuildings.Building(5272, 50101, 0, 0));
        player.Buildings.Add(new PlayerBuildings.Building(5273, 130400, 0, 0));
        player.BuildQueue.Add(new PlayerBuildQueue.Order(2, 2, (int)BuildOrderType.Technology, CaptureTime.AddMinutes(-7), 0));

        await UpgradeAsync(new ManualClock(CaptureTime), player, 5273);

        Assert.Equal(130401, player.Buildings.Find(5273)!.TemplateId);
        Assert.Equal((4848, 950), (player.Castle.Gold, player.Castle.Crystals));
        Assert.Equal(
            [(1, 0), (2, 30)],
            player.BuildQueue.All.Select(order => (order.OrderId, order.RemainingSeconds(CaptureTime))).Order());
    }

    private static GamePlayer CapturePlayer(RecordingSession session, int grades, int gold, int townHall)
    {
        var player = new GamePlayer(287);

        player.Add(new PlayerProfile("Xiaojian", 1, 2, 1, 2, grades, 0, 0, 0, 2, 20000, new byte[255], 0));
        player.Add(new PlayerCastle(765959, "Xiaojian", 100000068, 26, 46, 0, 1, 1, 500, 0, gold, 1000, CaptureTime));
        player.Add(new PlayerBuildings([
            new PlayerBuildings.Building(5271, 40201, 0, 0),
            new PlayerBuildings.Building(5270, 120101, 900, 0),
            new PlayerBuildings.Building(5269, townHall, 0, 5),
        ]));
        player.Add(new PlayerPawns([]));
        player.Add(new PlayerLands([]));
        player.Add(new PlayerBuildQueue([new PlayerBuildQueue.Order(1, 1, (int)BuildOrderType.Building, CaptureTime.AddMinutes(-7), 0)]));
        player.Bind(session);

        return player;
    }

    private static async Task UpgradeAsync(TimeProvider clock, GamePlayer player, int buildingId)
    {
        var handler = new BuildingUpgradeHandler(TestTemplates.Catalog(), TestRules.Default, TestServices.OfflineBuildingCreator(), clock, NullLogger<BuildingUpgradeHandler>.Instance);
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await handler.HandleAsync(client, TestPacketHeader.For(Opcode.BuildingUpgrade), new BuildingOptionReqMsg { BuildingId = buildingId });
    }

    private static string Hex(object message)
    {
        using var stream = new MemoryStream();
        Serializer.NonGeneric.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }
}
