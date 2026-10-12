using com.road.yishi.proto.battle;
using com.road.yishi.proto.campaign;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ArmyMsg = com.road.yishi.proto.army.ArmyMsg;
using MapUpdatedMsg = com.road.yishi.proto.army.MapUpdatedMsg;

namespace Game.Server.Tests;

public class BattleStartTests
{
    [Fact]
    public async Task ReachingTheFirstHunterPreparesItsBattle()
    {
        var (player, session) = OnMap(10001, 40, 60);

        await ArriveAsync(player, 1000103);

        Assert.Equal([Opcode.MapUpdated, Opcode.CampaignNodeUpdate, Opcode.CampaignArmy, Opcode.BattlePrepare], session.Sent.Select(sent => sent.Opcode));

        var army = Assert.IsType<MapUpdatedMsg>(session.Sent.ElementAt(0).Message);
        var node = Assert.IsType<CampaignNodeUpdateMsg>(session.Sent.ElementAt(1).Message);
        var position = Assert.IsType<ArmyMsg>(session.Sent.ElementAt(2).Message);
        var prepare = Assert.IsType<BattlePrepareMsg>(session.Sent.ElementAt(3).Message);
        var fight = Assert.IsType<PlayerBattle.Fight>(player.Battle.Current);

        Assert.Equal((3, (int)ArmyState.Fighting, 100000031), (army.UpdatedType, army.Army.State, army.Army.MapId));
        Assert.Equal((27656, (int)CampaignNodeState.Fighting, player.PlayerId), (node.NodeId, node.NodeState, node.UserId));
        Assert.Equal((40, 60, (int)ArmyState.Fighting), (position.CurPosX, position.CurPosY, position.State));
        Assert.Equal((fight.BattleId, 6, 10001, 1, 2), (prepare.BattleId, prepare.BattleType, prepare.MapTempId, prepare.Side, prepare.AttackModel));

        var hero = Assert.Single(prepare.Heros);
        var soldier = Assert.Single(prepare.Soldiers);

        Assert.Equal((1, player.PlayerId, 2, 4, 200, 100, 4500), (hero.LivingId, hero.UserId, hero.TempId, hero.Pos, hero.MaxHp, hero.Captain, hero.CastTime));
        Assert.Equal([20711, 20811], hero.SkillIds);
        Assert.Equal((2, 2001, 2, 5, 4), (soldier.LivingId, soldier.TempId, soldier.Side, soldier.Pos, soldier.Hp));
        Assert.Equal([20811, 20711], prepare.CoolDowns.Select(coolDown => coolDown.TemplatedId));
        Assert.False(prepare.ShouldSerializeCountDown());
    }

    [Fact]
    public async Task TheBattlesOfTheSecondMapBringTinaAlong()
    {
        var (player, session) = OnMap(10002, 46, 53);

        await ArriveAsync(player, 1000203);

        var prepare = Assert.IsType<BattlePrepareMsg>(session.Sent.Last().Message);
        var tina = prepare.Heros.Single(hero => hero.Type == 3);

        Assert.Equal(18, prepare.BattleType);
        Assert.Equal((2, 1005, "Tina", 1, 6, 0, "monster018A", ""), (tina.LivingId, tina.TempId, tina.NickName, tina.Side, tina.Pos, tina.UserId, tina.Res, tina.ServerName));
        Assert.Equal([3, 4], prepare.Soldiers.Select(soldier => soldier.LivingId));
    }

    [Fact]
    public async Task TheBattleStartsOnceItsClientHasLoaded()
    {
        var (player, session) = OnMap(10001, 40, 60);
        await ArriveAsync(player, 1000103);
        var battleId = player.Battle.Current!.BattleId;
        session.Sent.Clear();

        await LoadOverAsync(player, "another-battle");
        Assert.Empty(session.Sent);

        await LoadOverAsync(player, battleId);
        await LoadOverAsync(player, battleId);

        Assert.Equal([Opcode.BattleStart, Opcode.BattleAttack], session.Sent.Select(sent => sent.Opcode));

        var start = Assert.IsType<BattleStartMsg>(session.Sent.First().Message);

        Assert.Equal((0, 6, 60000), (start.Frame, start.mainType, start.CountDown));
    }

    [Fact]
    public async Task LoadingWithoutABattleDoesNothing()
    {
        var (player, session) = OnMap(10001, 40, 60);

        await LoadOverAsync(player, "1f7a930b-7ab2-415a-92f3-1e8064e08a67");

        Assert.Empty(session.Sent);
    }

    private static (GamePlayer Player, RecordingSession Session) OnMap(int mapId, int posX, int posY)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Novato(session);
        player.Campaign.Enter(mapId, posX, posY);

        return (player, session);
    }

    private static async Task ArriveAsync(GamePlayer player, int campDataId)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new CampaignArriveHandler(TestCampaignNodes.Scripts, TestCampaignNodes.ScriptPackets(), NullLogger<CampaignArriveHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = campDataId, ParaBool1 = true });
    }

    private static async Task LoadOverAsync(GamePlayer player, string battleId)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new BattleLoadOverHandler(TestCampaignNodes.Runner(new NeverTimeProvider()), NullLogger<BattleLoadOverHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.BattleLoadOver), new LoadOverMsg { ArmyId = player.PlayerId, BattleId = battleId });
    }
}
