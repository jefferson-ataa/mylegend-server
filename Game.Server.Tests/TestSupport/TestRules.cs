using Game.Server.Infrastructure;

namespace Game.Server.Tests.TestSupport;

internal static class TestRules
{
    internal static readonly GameRules Default = GameRules.LoadDefault();

    internal static GameRules With(bool? depotRaisesMax = null, bool? accruesOffline = null) =>
        Default with
        {
            Gold = Default.Gold with
            {
                DepotRaisesMax = Default.Gold.DepotRaisesMax with { Value = depotRaisesMax ?? Default.Gold.DepotRaisesMax.Value },
                AccruesOffline = Default.Gold.AccruesOffline with { Value = accruesOffline ?? Default.Gold.AccruesOffline.Value },
            },
        };
}
