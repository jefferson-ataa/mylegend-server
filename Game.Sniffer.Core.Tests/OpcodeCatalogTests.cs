using com.road.yishi.proto.battle;
using com.road.yishi.proto.campaign;
using com.road.yishi.proto.player;
using com.road.yishi.proto.worldmap;
using Game.Sniffer.Core.Protocol;
using ArmyMsg = com.road.yishi.proto.army.ArmyMsg;

namespace Game.Sniffer.Core.Tests;

public class OpcodeCatalogTests
{
    [Theory]
    [InlineData(150, typeof(ArmyMsg))]
    [InlineData(157, typeof(BattlePrepareMsg))]
    [InlineData(156, typeof(BattleStartMsg))]
    [InlineData(153, typeof(AttackOrderMsg))]
    [InlineData(154, typeof(PrepareOverMsg))]
    [InlineData(69, typeof(UserStopMsg))]
    [InlineData(137, typeof(CampaignReportMsg))]
    [InlineData(143, typeof(PlayerMovieMsg))]
    [InlineData(10007, typeof(LoadOverMsg))]
    [InlineData(10018, typeof(LoadOverMsg))]
    [InlineData(5124, typeof(PosMoveMsg))]
    [InlineData(5125, typeof(CampaignReqMsg))]
    [InlineData(8196, typeof(NodeLockReqMsg))]
    public void ResolvesTheMessageOfOpcodesTheGeneratorUsedToMiss(int code, Type expected)
    {
        Assert.True(OpcodeCatalog.TryGet((ushort)code, out var info));
        Assert.Equal(expected, info.MessageType);
    }
}
