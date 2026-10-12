using com.road.yishi.proto.battle;
using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class BattlePauseTests
{
    [Fact]
    public async Task APauseBeforeLoadingHoldsTheBattleUntilTheTutorialResumesIt()
    {
        var (player, session, fight, runner) = await InBattleAsync(10001, 1000104, 55, 50, new NeverTimeProvider());

        await PauseAsync(player, runner, fight.BattleId);
        var stopped = Assert.IsType<UserStopMsg>(Assert.Single(session.Sent).Message);
        Assert.Equal((1, 0), (stopped.Type, stopped.Order));
        session.Sent.Clear();

        await LoadOverAsync(player, runner, fight.BattleId);
        Assert.Empty(session.Sent);

        await SkillAsync(player, runner, fight.BattleId, 20711);
        var skill = Assert.IsType<HeroOrderMsg>(Assert.Single(session.Sent).Message);
        Assert.Equal((fight.BattleId, 1, 20711, 0), (skill.BattleId, skill.HeroIndexId, skill.SkillId, skill.Result));
        Assert.Equal([2], skill.TargetIndexs);
        session.Sent.Clear();

        await ResumeAsync(player, runner, fight.BattleId);

        Assert.Equal([Opcode.BattleStart, Opcode.BattleAttack, Opcode.BattleAttack, Opcode.BattleAttack], session.Sent.Select(sent => sent.Opcode));
        Assert.True(fight.Started);
    }

    [Fact]
    public async Task EachScriptedSkillIsGrantedOnceAndAnUnscriptedOneIsRefused()
    {
        var (player, session, fight, runner) = await InBattleAsync(10001, 1000106, 70, 18, new NeverTimeProvider());
        await LoadOverAsync(player, runner, fight.BattleId);
        session.Sent.Clear();

        await SkillAsync(player, runner, fight.BattleId, 20711);
        await SkillAsync(player, runner, fight.BattleId, 20711);
        await SkillAsync(player, runner, fight.BattleId, 20711);
        await SkillAsync(player, runner, fight.BattleId, 20811);

        var answers = session.Sent.Select(sent => Assert.IsType<HeroOrderMsg>(sent.Message)).ToArray();

        Assert.Equal([0, 0, 1, 1], answers.Select(answer => answer.Result));
        Assert.Equal([4], answers[0].TargetIndexs);
        Assert.Equal([2], answers[1].TargetIndexs);
        Assert.Null(answers[3].TargetIndexs);
    }

    [Fact]
    public async Task APausedBattleOnlyEndsAfterTheResume()
    {
        var (player, session, fight, runner) = await InBattleAsync(10001, 1000103, 40, 60, new InstantTimeProvider());

        await PauseAsync(player, runner, fight.BattleId);
        await LoadOverAsync(player, runner, fight.BattleId);
        await Task.Delay(200);

        Assert.Same(fight, player.Battle.Current);

        await ResumeAsync(player, runner, fight.BattleId);

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (player.Battle.Current is not null && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }

        Assert.Null(player.Battle.Current);
        Assert.Contains(session.Sent, sent => sent.Opcode == Opcode.BattleReport);
    }

    [Fact]
    public async Task APauseMidBattleKeepsTheFramesAlreadyPlayed()
    {
        var (player, _, fight, runner) = await InBattleAsync(10001, 1000103, 40, 60, new NeverTimeProvider());
        await LoadOverAsync(player, runner, fight.BattleId);

        fight.StopClock(DateTimeOffset.UtcNow.AddSeconds(2));

        Assert.InRange(fight.FramesLeft, 188 - 51, 188 - 49);
    }

    [Fact]
    public async Task RequestsForAnotherBattleAreIgnored()
    {
        var (player, session, fight, runner) = await InBattleAsync(10001, 1000103, 40, 60, new NeverTimeProvider());

        await PauseAsync(player, runner, "another-battle");
        await SkillAsync(player, runner, "another-battle", 20711);
        await ResumeAsync(player, runner, "another-battle");

        Assert.Empty(session.Sent);
        Assert.False(fight.Paused);
    }

    private static async Task<(GamePlayer Player, RecordingSession Session, PlayerBattle.Fight Fight, BattleRunner Runner)> InBattleAsync(
        int mapId,
        int campDataId,
        int posX,
        int posY,
        TimeProvider clock)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Campaign.Enter(mapId, posX, posY);

        var node = TestCampaignNodes.Scripts.Find(mapId, campDataId)!;
        var battleStep = node.Steps.Single(step => step.Actions.Any(action => action.Type == CampaignActionType.Battle));
        var client = Client(player);

        foreach (var step in node.Steps.TakeWhile(step => step != battleStep).Append(battleStep))
        {
            if (step.On == CampaignTrigger.Arrive)
            {
                await new CampaignArriveHandler(TestCampaignNodes.Scripts, TestCampaignNodes.ScriptPackets(), NullLogger<CampaignArriveHandler>.Instance)
                    .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = campDataId, ParaBool1 = true });
            }
            else
            {
                await new CampaignCallbackHandler(TestCampaignNodes.Scripts, TestCampaignNodes.ScriptPackets(), NullLogger<CampaignCallbackHandler>.Instance)
                    .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignCallback), new CallBackReqMsg { MapId = step.Script, NodeId = campDataId, Cmd = 2 });
            }
        }

        session.Sent.Clear();

        return (player, session, player.Battle.Current!, TestCampaignNodes.Runner(clock));
    }

    private static GameClient Client(GamePlayer player)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return client;
    }

    private static Task LoadOverAsync(GamePlayer player, BattleRunner runner, string battleId) =>
        new BattleLoadOverHandler(runner, NullLogger<BattleLoadOverHandler>.Instance)
            .HandleAsync(Client(player), TestPacketHeader.For(Opcode.BattleLoadOver), new LoadOverMsg { ArmyId = player.PlayerId, BattleId = battleId }).AsTask();

    private static Task PauseAsync(GamePlayer player, BattleRunner runner, string battleId) =>
        new BattlePauseHandler(runner, NullLogger<BattlePauseHandler>.Instance)
            .HandleAsync(Client(player), TestPacketHeader.For(Opcode.BattlePause), new BattleReqMsg { battleId = battleId }).AsTask();

    private static Task ResumeAsync(GamePlayer player, BattleRunner runner, string battleId) =>
        new BattleResumeHandler(runner, NullLogger<BattleResumeHandler>.Instance)
            .HandleAsync(Client(player), TestPacketHeader.For(Opcode.BattleResume), new BattleReqMsg { battleId = battleId }).AsTask();

    private static Task SkillAsync(GamePlayer player, BattleRunner runner, string battleId, int skillId) =>
        new BattleSkillHandler(runner, NullLogger<BattleSkillHandler>.Instance)
            .HandleAsync(Client(player), TestPacketHeader.For(Opcode.BattleUseSkill), new UseSkillMsg { BattleId = battleId, HeroId = 1, SkillId = skillId }).AsTask();
}
