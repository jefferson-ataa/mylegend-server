using System.Net;
using Game.Server.Infrastructure;
using Game.Server.Logic;
using Game.Server.Packets.Sending;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests.TestSupport;

internal static class TestCampaignNodes
{
    internal static readonly CampaignNodes Default = CampaignNodes.LoadDefault();

    internal static readonly CampaignScripts Scripts = CampaignScripts.LoadDefault();

    internal static readonly ServerSettings Settings = new(IPAddress.Loopback, 0, 4096, 4, null);

    internal static CampaignScriptPackets ScriptPackets()
    {
        var armyPackets = new ArmyPackets(TestTemplates.Catalog(), TestRules.Default);

        return new CampaignScriptPackets(Default, Packets(), TestRules.Default, armyPackets, BattlePackets(armyPackets), TestTemplates.Catalog(), NullLogger<CampaignScriptPackets>.Instance);
    }

    internal static CampaignPackets Packets() => new(Default);

    internal static CampaignPatrol Patrol(TimeProvider? clock = null) =>
        new(Scripts, Default, TestRules.Default, clock ?? TimeProvider.System, NullLogger<CampaignPatrol>.Instance);

    internal static Game.Server.Packets.Handlers.CampaignArriveHandler ArriveHandler(CampaignScriptPackets? packets = null, ItemCreator? itemCreator = null) =>
        new(
            Scripts,
            Default,
            packets ?? ScriptPackets(),
            itemCreator ?? TestServices.OfflineItemCreator(),
            new ItemPackets(TestRules.Default),
            TestTemplates.Catalog(),
            TestRules.Default,
            TimeProvider.System,
            NullLogger<Game.Server.Packets.Handlers.CampaignArriveHandler>.Instance);

    internal static BattleRunner Runner(TimeProvider? clock = null, IServiceScopeFactory? scopes = null)
    {
        var armyPackets = new ArmyPackets(TestTemplates.Catalog(), TestRules.Default);

        return new BattleRunner(
            BattlePackets(armyPackets),
            armyPackets,
            new PlayerPackets(TestTemplates.Catalog()),
            ScriptPackets(),
            new QuestPackets(TimeProvider.System),
            OuterCityLands.LoadDefault(),
            Default,
            TestTemplates.Catalog(),
            TestRules.Default,
            scopes ?? new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            new ItemPackets(TestRules.Default),
            new BuildQueuePackets(TimeProvider.System),
            TestDailyGuide.Create(clock),
            new Random(0),
            clock ?? TimeProvider.System,
            NullLogger<BattleRunner>.Instance);
    }

    private static BattlePackets BattlePackets(ArmyPackets armyPackets) =>
        new(armyPackets, TestTemplates.Catalog(), TestRules.Default, Settings);
}
