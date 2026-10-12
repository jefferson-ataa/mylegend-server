using com.road.yishi.proto.battle;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using MapUpdatedMsg = com.road.yishi.proto.army.MapUpdatedMsg;

namespace Game.Server.Tests;

public class FightSpecialBossHandlerTests
{
    [Fact]
    public async Task TheTutorialOpensTheBattleToRetakeTheCastle()
    {
        var session = new RecordingSession();
        var player = AtTutorialStep(session, 18640);

        await HandleAsync(player);

        Assert.Equal([Opcode.MapUpdated, Opcode.MapUpdated, Opcode.BattlePrepare], session.Sent.Select(sent => sent.Opcode));
        Assert.Equal((int)ArmyState.Fighting, Assert.IsType<MapUpdatedMsg>(session.Sent.First().Message).Army.State);

        var prepare = Assert.IsType<BattlePrepareMsg>(session.Sent.Last().Message);

        Assert.Equal((15, 1), (prepare.BattleType, prepare.MapTempId));
        Assert.Equal([4, 5, 6, 7, 1], prepare.Heros.Select(hero => hero.LivingId));
        Assert.Equal((player.PlayerId, 6, 50), (prepare.Heros[3].UserId, prepare.Heros[3].Pos, prepare.Heros[3].Sp));
        Assert.Equal(("Tau Machado", 2), (prepare.Heros[4].NickName, prepare.Heros[4].Side));
        Assert.False(player.Battle.Current!.InCampaign);
    }

    [Fact]
    public async Task WinningItTakesTheArmyBackWithoutTouchingACampaign()
    {
        var session = new RecordingSession();
        var player = AtTutorialStep(session, 18640);
        await HandleAsync(player);
        var fight = player.Battle.Current!;
        session.Sent.Clear();

        await TestCampaignNodes.Runner().FinishAsync(player, fight, CancellationToken.None);

        Assert.Equal([Opcode.BattleOver, Opcode.BattleReport, Opcode.MapUpdated, Opcode.MapUpdated], session.Sent.Select(sent => sent.Opcode));

        var over = Assert.IsType<PrepareOverMsg>(session.Sent.First().Message);
        var report = Assert.IsType<BattleReportMsg>(session.Sent.ElementAt(1).Message);

        Assert.Equal([4, 5, 6, 7], over.PrepareOverLivings.Select(living => living.LivingId));
        Assert.Equal((1, 0, 1), (report.BattleResult, report.GpBonus, report.BattleScene));
        Assert.Equal((int)ArmyState.Idle, Assert.IsType<MapUpdatedMsg>(session.Sent.Last().Message).Army.State);
        Assert.Equal(50, player.Battle.HeroSp);
        Assert.Null(player.Battle.Current);
    }

    [Fact]
    public async Task OnlyOpensBeforeTheTutorialStepThatFollowsIt()
    {
        var session = new RecordingSession();

        await HandleAsync(AtTutorialStep(session, 19000));

        Assert.Empty(session.Sent);
    }

    [Fact]
    public async Task DoesNotOpenASecondBattle()
    {
        var session = new RecordingSession();
        var player = AtTutorialStep(session, 18640);
        await HandleAsync(player);
        session.Sent.Clear();

        await HandleAsync(player);

        Assert.Empty(session.Sent);
    }

    private static GamePlayer AtTutorialStep(RecordingSession session, int noviceProcess)
    {
        var player = TestPlayers.Novato(session);
        player.Profile.SetNoviceProcess(noviceProcess);

        return player;
    }

    private static async Task HandleAsync(GamePlayer player)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        var army = new ArmyPackets(TestTemplates.Catalog(), TestRules.Default);

        await new FightSpecialBossHandler(
                TestCampaignNodes.Scripts,
                TestRules.Default,
                army,
                new BattlePackets(army, TestTemplates.Catalog(), TestRules.Default, TestCampaignNodes.Settings),
                NullLogger<FightSpecialBossHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.FightSpecialBoss), new EmptyMessage());
    }
}
