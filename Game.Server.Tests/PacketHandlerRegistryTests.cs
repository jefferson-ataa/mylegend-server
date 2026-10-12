using com.road.yishi.proto.player;
using Game.Server.Enums;
using Game.Server.Tests.Fixtures;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.DependencyInjection;

namespace Game.Server.Tests;

public class PacketHandlerRegistryTests
{
    [Theory]
    [InlineData(false, new[] { Opcode.LoginGateway, Opcode.LoginLoadReq, Opcode.PlayerClientState, Opcode.CastleUpdateReq, Opcode.BuildingUpgrade, Opcode.LoadBuildOrderReq, Opcode.PlayerNovice, Opcode.BuildingInit, Opcode.CampaignTraining, Opcode.CampaignMove, Opcode.CampaignArrive, Opcode.CampaignCallback, Opcode.BattleLoadOver, Opcode.BattlePause, Opcode.BattleResume, Opcode.BattleUseSkill, Opcode.QuestAdd, Opcode.QuestFinish, Opcode.OuterCityPhysics, Opcode.OuterCityArmies, Opcode.HeroFastKey, Opcode.CampaignExit, Opcode.FightSpecialBoss, Opcode.ArmyRecruit, Opcode.ArmyEdit, Opcode.OuterCityMove, Opcode.OuterCityAttack, Opcode.LandGiveUp, Opcode.ItemMove, Opcode.ItemUse, Opcode.CampaignEnter, Opcode.CampaignSystemArmyReq, Opcode.CampaignFogData, Opcode.NodeLock, Opcode.CampaignFinishReq, Opcode.CampaignCardTake, Opcode.BuildOrderQuick, Opcode.BuildOrderAdd, Opcode.TaxCollect, Opcode.InviteInfoList, Opcode.ShopHasBuy, Opcode.LuckyRefresh, Opcode.LeedClient, Opcode.RefiningSoulRefresh, Opcode.MountAvatarList, Opcode.FashionInfo, Opcode.LuckySwap, Opcode.LeedReward, Opcode.RefiningSoulSwap })]
    [InlineData(true, new[] { Opcode.LoginGateway, Opcode.LoginLoadReq, Opcode.PlayerClientState, Opcode.CastleUpdateReq, Opcode.BuildingUpgrade, Opcode.LoadBuildOrderReq, Opcode.PlayerNovice, Opcode.BuildingInit, Opcode.CampaignTraining, Opcode.CampaignMove, Opcode.CampaignArrive, Opcode.CampaignCallback, Opcode.BattleLoadOver, Opcode.BattlePause, Opcode.BattleResume, Opcode.BattleUseSkill, Opcode.QuestAdd, Opcode.QuestFinish, Opcode.OuterCityPhysics, Opcode.OuterCityArmies, Opcode.HeroFastKey, Opcode.CampaignExit, Opcode.FightSpecialBoss, Opcode.ArmyRecruit, Opcode.ArmyEdit, Opcode.OuterCityMove, Opcode.OuterCityAttack, Opcode.LandGiveUp, Opcode.ItemMove, Opcode.ItemUse, Opcode.CampaignEnter, Opcode.CampaignSystemArmyReq, Opcode.CampaignFogData, Opcode.NodeLock, Opcode.CampaignFinishReq, Opcode.CampaignCardTake, Opcode.BuildOrderQuick, Opcode.BuildOrderAdd, Opcode.TaxCollect, Opcode.InviteInfoList, Opcode.ShopHasBuy, Opcode.LuckyRefresh, Opcode.LeedClient, Opcode.RefiningSoulRefresh, Opcode.MountAvatarList, Opcode.FashionInfo, Opcode.LuckySwap, Opcode.LeedReward, Opcode.RefiningSoulSwap })]
    public void RegistersTheHandlersOfTheServerAssembly(bool fakeModeEnabled, Opcode[] expected)
    {
        var registry = TestServices.CreateRegistry(fakeModeEnabled: fakeModeEnabled);

        Assert.Equal(expected.Select(opcode => (ushort)opcode).Order(), registry.RegisteredCodes.Order());
    }

    [Fact]
    public async Task ReturnsFalseForAnUnknownOpcode()
    {
        var client = FakeClientFactory.Create();

        var dispatched = await TestServices.CreateRegistry().TryDispatchAsync(client, TestPacketHeader.Create(65000), ReadOnlyMemory<byte>.Empty);

        Assert.False(dispatched);
    }

    [Fact]
    public async Task BuildsHandlersThroughDependencyInjection()
    {
        await using var services = TestServices.Create();
        var registry = TestServices.CreateRegistry(services, [typeof(HandlerWithDependency)]);
        var client = FakeClientFactory.Create();

        await registry.TryDispatchAsync(client, TestPacketHeader.Create(9005), ReadOnlyMemory<byte>.Empty);
        await registry.TryDispatchAsync(client, TestPacketHeader.Create(9005), ReadOnlyMemory<byte>.Empty);

        Assert.Equal(2, services.GetRequiredService<FixtureDependency>().Calls);
    }

    [Fact]
    public void ThrowsWhenTwoHandlersClaimTheSameOpcode()
    {
        var candidates = new[] { typeof(DuplicateHandlerA), typeof(DuplicateHandlerB) };

        var exception = Assert.Throws<InvalidOperationException>(() => TestServices.CreateRegistry(TestServices.Create(), candidates));

        Assert.Contains("9001", exception.Message);
    }

    [Fact]
    public void ThrowsWhenAHandlerDoesNotImplementIPacketHandler()
    {
        var candidates = new[] { typeof(HandlerWithoutInterface) };

        Assert.Throws<InvalidOperationException>(() => TestServices.CreateRegistry(TestServices.Create(), candidates));
    }

    [Fact]
    public void ThrowsWhenAHandlerImplementsIPacketHandlerMoreThanOnce()
    {
        var candidates = new[] { typeof(HandlerWithTwoInterfaces) };

        Assert.Throws<InvalidOperationException>(() => TestServices.CreateRegistry(TestServices.Create(), candidates));
    }

    [Fact]
    public async Task FakeModeDisabledKeepsOnlyTheRealHandlerRegistered()
    {
        RealHandlerForFakeOverride.WasCalled = false;
        FakeHandlerOverridingReal.WasCalled = false;

        var candidates = new[] { typeof(RealHandlerForFakeOverride), typeof(FakeHandlerOverridingReal) };
        var registry = TestServices.CreateRegistry(TestServices.Create(), candidates, fakeModeEnabled: false);

        var dispatched = await registry.TryDispatchAsync(
            FakeClientFactory.Create(),
            TestPacketHeader.For(Opcode.LoginGateway),
            TestPackets.Serialize(new LoginReqMsg()));

        Assert.True(dispatched);
        Assert.True(RealHandlerForFakeOverride.WasCalled);
        Assert.False(FakeHandlerOverridingReal.WasCalled);
    }

    [Fact]
    public async Task FakeModeEnabledOverridesTheRealHandlerForTheSameOpcode()
    {
        RealHandlerForFakeOverride.WasCalled = false;
        FakeHandlerOverridingReal.WasCalled = false;

        var candidates = new[] { typeof(RealHandlerForFakeOverride), typeof(FakeHandlerOverridingReal) };
        var registry = TestServices.CreateRegistry(TestServices.Create(), candidates, fakeModeEnabled: true);

        await registry.TryDispatchAsync(
            FakeClientFactory.Create(),
            TestPacketHeader.For(Opcode.LoginGateway),
            TestPackets.Serialize(new LoginReqMsg()));

        Assert.False(RealHandlerForFakeOverride.WasCalled);
        Assert.True(FakeHandlerOverridingReal.WasCalled);
    }

    [Fact]
    public void ThrowsWhenTwoFakeHandlersClaimTheSameOpcode()
    {
        var candidates = new[] { typeof(DuplicateFakeHandlerA), typeof(DuplicateFakeHandlerB) };

        var exception = Assert.Throws<InvalidOperationException>(
            () => TestServices.CreateRegistry(TestServices.Create(), candidates, fakeModeEnabled: true));

        Assert.Contains("9004", exception.Message);
    }
}
