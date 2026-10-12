using com.road.yishi.proto.battle;
using com.road.yishi.proto.campaign;
using com.road.yishi.proto.chat;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ArmyMsg = com.road.yishi.proto.army.ArmyMsg;

namespace Game.Server.Tests;

public class BattleFinishTests
{
    [Fact]
    public async Task TheBattleStartsWithTheWholeScriptOfActions()
    {
        var (player, session, fight) = await InBattleAsync(10002, 1000203, 46, 53);

        TestCampaignNodes.Runner(new NeverTimeProvider()).Start(player, fight);

        Assert.Equal([Opcode.BattleStart, Opcode.BattleAttack, Opcode.BattleAttack, Opcode.BattleAttack, Opcode.BattleAttack], session.Sent.Select(sent => sent.Opcode));

        var orders = session.Sent.Skip(1).Select(sent => Assert.IsType<AttackOrderMsg>(sent.Message)).ToArray();
        var skill = orders[0];

        Assert.Equal([99, 136, 148, 221], orders.Select(order => order.ExecFrame));
        Assert.All(orders, order => Assert.Equal((fight.BattleId, order.Frame), (order.BattleId, order.ExecFrame)));
        Assert.Equal((20811, 1, 11, -10), (skill.OrderId, skill.LivingId, skill.Sp, skill.SpAdded));
        Assert.Equal([(3, 58, 0, 0), (3, 57, 0, 1)], skill.Damages.Select(damage => (damage.LivingId, damage.DamageValue, damage.LeftValue, damage.Order)));
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}$", skill.AttackMillis);
        Assert.True(fight.Loaded);
    }

    [Fact]
    public async Task WinningGivesTheExperienceAndTakesTheArmyBackToTheMap()
    {
        var (player, session, fight) = await InBattleAsync(10001, 1000103, 40, 60);

        await TestCampaignNodes.Runner().FinishAsync(player, fight, CancellationToken.None);

        Assert.Equal(
            [
                Opcode.BattleOver, Opcode.PlayerInfo, Opcode.ChatChannel, Opcode.BattleReport,
                Opcode.ArmySerial, Opcode.ArmyPawnUpdated, Opcode.MapUpdated, Opcode.CampaignNodeUpdate, Opcode.CampaignArmy,
            ],
            session.Sent.Select(sent => sent.Opcode));

        var over = Assert.IsType<PrepareOverMsg>(session.Sent.ElementAt(0).Message);
        var chat = Assert.IsType<ChatChannelMsg>(session.Sent.ElementAt(2).Message);
        var report = Assert.IsType<BattleReportMsg>(session.Sent.ElementAt(3).Message);
        var node = Assert.IsType<CampaignNodeUpdateMsg>(session.Sent.ElementAt(7).Message);
        var army = Assert.IsType<ArmyMsg>(session.Sent.ElementAt(8).Message);

        Assert.Equal((188, 3, 1, 2), (over.Frame, over.PrepareOverLivings[0].CalcType, over.PrepareOverLivings[0].LivingId, over.PrepareOverLivings[0].Sp));
        Assert.Equal((3, "Experiência obtida 5"), (chat.Channel, chat.EncodeMsg));
        Assert.Equal((1, 5, 3), (report.BattleResult, report.GpBonus, report.BattleScene));
        Assert.Equal((27656, (int)CampaignNodeState.Destroyed, 2101), (node.NodeId, node.NodeState, node.sonType));
        Assert.True(Guid.TryParse(node.UuId, out _));
        Assert.Equal((40, 60, (int)ArmyState.Idle), (army.CurPosX, army.CurPosY, army.State));
        Assert.Equal(5, player.Profile.Gp);
        Assert.Equal(2, player.Battle.HeroSp);
        Assert.Equal(5, player.Battle.GpToShow);
        Assert.Null(player.Battle.Current);
    }

    [Fact]
    public async Task WinningOverTheFurbolgOpensTheNextNode()
    {
        var (player, session, fight) = await InBattleAsync(10001, 1000106, 70, 18);

        await TestCampaignNodes.Runner().FinishAsync(player, fight, CancellationToken.None);

        var opened = Assert.IsType<CampaignNodeUpdateMsg>(session.Sent.Last().Message);

        Assert.Equal((27661, (int)CampaignNodeState.Open, 2301), (opened.NodeId, opened.NodeState, opened.sonType));
        Assert.Equal(21, player.Battle.HeroSp);
    }

    [Fact]
    public async Task TheBattleEndsByItselfWhenItsLastFrameIsReached()
    {
        var (player, session, fight) = await InBattleAsync(10001, 1000103, 40, 60);

        TestCampaignNodes.Runner(new InstantTimeProvider()).Start(player, fight);

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (player.Battle.Current is not null && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }

        Assert.Null(player.Battle.Current);
        Assert.Contains(session.Sent, sent => sent.Opcode == Opcode.BattleReport);
    }

    [Fact]
    public async Task ABattleThatIsNoLongerCurrentDoesNotEnd()
    {
        var (player, session, fight) = await InBattleAsync(10001, 1000103, 40, 60);
        player.Battle.End();

        TestCampaignNodes.Runner(new InstantTimeProvider()).Start(player, fight);
        await Task.Delay(200);

        Assert.DoesNotContain(session.Sent, sent => sent.Opcode == Opcode.BattleReport);
    }

    private static async Task<(GamePlayer Player, RecordingSession Session, PlayerBattle.Fight Fight)> InBattleAsync(int mapId, int campDataId, int posX, int posY)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Campaign.Enter(mapId, posX, posY);

        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        var node = TestCampaignNodes.Scripts.Find(mapId, campDataId)!;
        var battleStep = node.Steps.Single(step => step.Actions.Any(action => action.Type == CampaignActionType.Battle));
        var arrive = new CampaignArriveHandler(TestCampaignNodes.Scripts, TestCampaignNodes.ScriptPackets(), NullLogger<CampaignArriveHandler>.Instance);
        var callback = new CampaignCallbackHandler(TestCampaignNodes.Scripts, TestCampaignNodes.ScriptPackets(), NullLogger<CampaignCallbackHandler>.Instance);

        foreach (var step in node.Steps.TakeWhile(step => step != battleStep).Append(battleStep))
        {
            if (step.On == CampaignTrigger.Arrive)
            {
                await arrive.HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = campDataId, ParaBool1 = true });
            }
            else
            {
                await callback.HandleAsync(client, TestPacketHeader.For(Opcode.CampaignCallback), new CallBackReqMsg { MapId = step.Script, NodeId = campDataId, Cmd = 2 });
            }
        }

        session.Sent.Clear();

        return (player, session, player.Battle.Current!);
    }
}
