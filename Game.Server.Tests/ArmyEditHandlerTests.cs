using com.road.yishi.proto.army;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class ArmyEditHandlerTests
{
    [Fact]
    public async Task PuttingLancersInTheArmyTakesThemFromTheCastleAsTheOriginalServerDid()
    {
        var session = new RecordingSession();
        var player = WithLancers(session, 900);

        await HandleAsync(player, 10101, 150);

        Assert.Equal([Opcode.ArmySerial, Opcode.ArmyEdited, Opcode.ArmyPawnUpdated], session.Sent.Select(sent => sent.Opcode));

        var army = Assert.IsType<ArmyMsg>(session.Sent.ElementAt(0).Message);
        var edited = Assert.IsType<ArmyEditRspMsg>(session.Sent.ElementAt(1).Message);
        var castle = Assert.IsType<ArmyPawnUpdatedMsg>(session.Sent.ElementAt(2).Message);

        Assert.Equal((player.PlayerId, 101, 10101, 150), (army.ArmyPawns[0].ArmyId, army.ArmyPawns[0].SonType, army.ArmyPawns[0].TempateId, army.ArmyPawns[0].OwnPawns));
        Assert.Equal(150, Assert.Single(edited.ArmyPawns).OwnPawns);
        Assert.Equal((0, 750), (castle.ArmyPawns[0].ArmyId, castle.ArmyPawns[0].OwnPawns));
        Assert.Equal(900, player.Pawns.Population);
    }

    [Fact]
    public async Task ANewCountReplacesTheOldOne()
    {
        var session = new RecordingSession();
        var player = WithLancers(session, 900);

        await HandleAsync(player, 10101, 150);
        await HandleAsync(player, 10101, 40);

        Assert.Equal((860, 40), (player.Pawns.Find(101)!.OwnPawns, player.Pawns.Find(101)!.InArmy));

        await HandleAsync(player, 10101, 0);

        Assert.Equal((900, 0), (player.Pawns.Find(101)!.OwnPawns, player.Pawns.Find(101)!.InArmy));
        Assert.Empty(Assert.IsType<ArmyEditRspMsg>(session.Sent.Reverse().Skip(1).First().Message).ArmyPawns);
    }

    [Theory]
    [InlineData(10101, 171, 0)]
    [InlineData(10101, 50, 1)]
    [InlineData(10201, 10, 0)]
    [InlineData(10101, -1, 0)]
    public async Task RefusesMoreThanTheLeadershipAnotherSlotOrATroopNotRecruited(int templateId, int count, int sites)
    {
        var session = new RecordingSession();
        var player = WithLancers(session, 900);

        await HandleAsync(player, templateId, count, sites);

        Assert.Empty(session.Sent);
        Assert.Equal(0, player.Pawns.Find(101)!.InArmy);
    }

    [Fact]
    public async Task CannotTakeMoreSoldiersThanThereAre()
    {
        var session = new RecordingSession();
        var player = WithLancers(session, 30);

        await HandleAsync(player, 10101, 31);

        Assert.Empty(session.Sent);
    }

    private static GamePlayer WithLancers(RecordingSession session, int count)
    {
        var player = TestPlayers.Heroi(session);
        player.Pawns.Recruit(101, 10101, count, 1);

        return player;
    }

    private static async Task HandleAsync(GamePlayer player, int templateId, int count, int sites = 0)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new ArmyEditHandler(TestTemplates.Catalog(), new ArmyPackets(TestTemplates.Catalog(), TestRules.Default), NullLogger<ArmyEditHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.ArmyEdit), new ArmyPawnInfoMsg { Sites = sites, TempateId = templateId, OwnPawns = count });
    }
}
