using com.road.yishi.proto.building;
using Game.Network.Protocol;
using Game.Server.Packets;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Handlers;
using Game.Server.Players;
using Game.Server.Players.BuildQueue;
using Game.Server.Players.Buildings;
using Game.Server.Players.Castle;
using Game.Server.Players.Profile;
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
        var (handler, client) = Handler(clock, player);

        clock.Advance(TimeSpan.FromSeconds(18));
        await handler.HandleAsync(client, TestPacketHeader.For(Opcode.BuildingUpgrade), new BuildingOptionReqMsg { BuildingId = 5269 });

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
    public void TheQueueIsFreeAgainOnceTheUpgradeTimeHasPassed()
    {
        var clock = new ManualClock(CaptureTime);
        var player = CapturePlayer(new RecordingSession(), grades: 7, gold: 10000, townHall: 90102);
        var upgrader = Upgrader(clock);

        Assert.True(upgrader.Upgrade(player, 5269).Succeeded);
        clock.Advance(TimeSpan.FromSeconds(14));
        Assert.Equal(BuildingUpgrader.FailureReason.QueueBusy, upgrader.Upgrade(player, 5269).Failure);

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(upgrader.Upgrade(player, 5269).Succeeded);
        Assert.Equal(90104, player.Buildings.Find(5269)!.TemplateId);
    }

    [Theory]
    [InlineData(3, 4848, 90103, 5269, BuildingUpgrader.FailureReason.PlayerLevelTooLow)]
    [InlineData(7, 4848, 90101, 5271, BuildingUpgrader.FailureReason.MissingPrerequisite)]
    [InlineData(7, 299, 90102, 5269, BuildingUpgrader.FailureReason.NotEnoughResources)]
    [InlineData(7, 4848, 90102, 9999, BuildingUpgrader.FailureReason.UnknownBuilding)]
    [InlineData(7, 4848, 90102, 5270, BuildingUpgrader.FailureReason.MaxLevel)]
    public void RefusedUpgradesLeaveTheBuildingsAndTheQueueUntouched(
        int grades,
        int gold,
        int townHall,
        int buildingId,
        BuildingUpgrader.FailureReason expected)
    {
        var player = CapturePlayer(new RecordingSession(), grades, gold, townHall);
        var buildings = player.Buildings.All.ToArray();
        var orders = player.BuildQueue.All.ToArray();

        var result = Upgrader(new ManualClock(CaptureTime)).Upgrade(player, buildingId);

        Assert.Equal(expected, result.Failure);
        Assert.Equal(buildings, player.Buildings.All);
        Assert.Equal(orders, player.BuildQueue.All);
        Assert.False(player.Buildings.IsDirty);
        Assert.False(player.BuildQueue.IsDirty);
    }

    [Fact]
    public void ABarracksUpgradeNeedsTheTownHallAtTheSameLevel()
    {
        var player = CapturePlayer(new RecordingSession(), grades: 7, gold: 4848, townHall: 90102);

        var result = Upgrader(new ManualClock(CaptureTime)).Upgrade(player, 5271);

        Assert.True(result.Succeeded);
        Assert.Equal(40202, player.Buildings.Find(5271)!.TemplateId);
        Assert.Equal(4848 - 130, player.Castle.Gold);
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
        player.Add(new PlayerBuildQueue([new PlayerBuildQueue.Order(1, 1, PlayerBuildQueue.Order.Building, CaptureTime.AddMinutes(-7), 0)]));
        player.Bind(session);

        return player;
    }

    private static BuildingUpgrader Upgrader(TimeProvider clock)
    {
        var templates = TestTemplates.Catalog();

        return new BuildingUpgrader(templates, new CastleEconomy(templates, clock), clock, NullLogger<BuildingUpgrader>.Instance);
    }

    private static (BuildingUpgradeHandler Handler, Game.Server.Network.GameClient Client) Handler(TimeProvider clock, GamePlayer player)
    {
        var templates = TestTemplates.Catalog();
        var economy = new CastleEconomy(templates, clock);
        var handler = new BuildingUpgradeHandler(
            new BuildingUpgrader(templates, economy, clock, NullLogger<BuildingUpgrader>.Instance),
            economy,
            NullLogger<BuildingUpgradeHandler>.Instance);

        var client = FakeClientFactory.Create();
        client.Player = player;

        return (handler, client);
    }

    private static string Hex(object message)
    {
        using var stream = new MemoryStream();
        Serializer.NonGeneric.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }
}
