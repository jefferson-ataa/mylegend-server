using Game.Server.Infrastructure;

namespace Game.Server.Tests.TestSupport;

internal static class TestCampaignNodes
{
    internal static readonly CampaignNodes Default = CampaignNodes.LoadDefault();

    internal static readonly CampaignScripts Scripts = CampaignScripts.LoadDefault();
}
