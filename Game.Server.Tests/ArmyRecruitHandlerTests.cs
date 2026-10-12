using com.road.yishi.proto.army;
using com.road.yishi.proto.castle;
using com.road.yishi.proto.chat;
using com.road.yishi.proto.quest;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class ArmyRecruitHandlerTests
{
    [Fact]
    public async Task RecruitingFillsTheResidenceWithLancersForFreeAsTheOriginalServerDid()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        var gold = player.Castle.Gold;

        await HandleAsync(player, 10101, 900);

        Assert.Equal([Opcode.CastleUpdate, Opcode.CastleUpdate, Opcode.ArmyPawnUpdated, Opcode.ChatNotice], session.Sent.Select(sent => sent.Opcode));

        var before = Assert.IsType<CastleYieldMsg>(session.Sent.ElementAt(0).Message);
        var after = Assert.IsType<CastleYieldMsg>(session.Sent.ElementAt(1).Message);
        var lancers = Assert.Single(Assert.IsType<ArmyPawnUpdatedMsg>(session.Sent.ElementAt(2).Message).ArmyPawns);
        var notice = Assert.IsType<ChatChannelMsg>(session.Sent.Last().Message);

        Assert.Equal((0, 900), (before.CurPopulation, before.MaxPopulation));
        Assert.Equal((900, 900), (after.CurPopulation, after.MaxPopulation));
        Assert.Equal((101, 10101, 900), (lancers.SonType, lancers.TempateId, lancers.OwnPawns));
        Assert.Equal((7, "Recrutamento de 900 Lanceiro concluído"), (notice.Channel, notice.EncodeMsg));
        Assert.True(player.Castle.Gold >= gold);
        Assert.True(player.Pawns.IsDirty);
    }

    [Fact]
    public async Task RecruitingLancersCountsForQuest52BetweenTheTwoResourceUpdates()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        player.Quests.Add(new PlayerQuests.Quest(52, 0, 0, 0, 0, 0, DateTime.UtcNow));

        await HandleAsync(player, 10101, 900);

        Assert.Equal(
            [Opcode.CastleUpdate, Opcode.QuestUpdated, Opcode.CastleUpdate, Opcode.ArmyPawnUpdated, Opcode.ChatNotice],
            session.Sent.Select(sent => sent.Opcode));

        var update = Assert.IsType<QuestUpdatedRspMsg>(session.Sent.ElementAt(1).Message);
        var quest = Assert.Single(update.Quests);

        Assert.Equal((52, 900), (quest.TemplateId, quest.Condition1));
        Assert.Equal(900, player.Quests.Find(52)!.Condition1);
        Assert.Equal(0, player.Quests.Find(80)!.Condition1);
    }

    [Fact]
    public async Task WhenRecruitingCostsGoldItTakesTheClientPrice()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, gold: 1000);
        var rules = TestRules.Default with { Army = TestRules.Default.Army with { RecruitCostsGold = TestRules.Default.Army.RecruitCostsGold with { Value = true } } };

        await HandleAsync(player, 10101, 300, rules);

        Assert.InRange(player.Castle.Gold, 400, 410);
        Assert.Equal(300, player.Pawns.Find(101)!.OwnPawns);
    }

    [Theory]
    [InlineData(10201, 10)]
    [InlineData(10101, 901)]
    [InlineData(10101, 0)]
    [InlineData(99999, 10)]
    public async Task RefusesALockedTroopMoreThanThePopulationAllowsOrNothing(int templateId, int count)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);

        await HandleAsync(player, templateId, count);

        Assert.Empty(session.Sent);
        Assert.Empty(player.Pawns.All);
    }

    [Fact]
    public async Task RecruitingAgainAddsToTheStock()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);

        await HandleAsync(player, 10101, 400);
        await HandleAsync(player, 10101, 500);
        await HandleAsync(player, 10101, 1);

        Assert.Equal(900, player.Pawns.Find(101)!.OwnPawns);
        Assert.Equal(900, player.Pawns.Population);
    }

    private static async Task HandleAsync(GamePlayer player, int templateId, int count, GameRules? rules = null)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new ArmyRecruitHandler(TestTemplates.Catalog(), rules ?? TestRules.Default, TimeProvider.System, new QuestPackets(TimeProvider.System), new ArmyPackets(TestTemplates.Catalog(), rules ?? TestRules.Default), NullLogger<ArmyRecruitHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.ArmyRecruit), new ArmyPawnInfoMsg { TempateId = templateId, OwnPawns = count });
    }
}
