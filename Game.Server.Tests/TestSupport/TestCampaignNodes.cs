using System.Net;
using Game.Server.Infrastructure;
using Game.Server.Packets.Sending;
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

        return new CampaignScriptPackets(
            Default,
            armyPackets,
            new BattlePackets(armyPackets, TestTemplates.Catalog(), Settings),
            NullLogger<CampaignScriptPackets>.Instance);
    }
}
