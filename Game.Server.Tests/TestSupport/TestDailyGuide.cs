using Game.Server.Logic;
using Game.Server.Packets.Sending;

namespace Game.Server.Tests.TestSupport;

internal static class TestDailyGuide
{
    internal static LeedPackets Packets(TimeProvider? clock = null) => new(TestTemplates.Catalog(), TestRules.Default, clock ?? TimeProvider.System);

    internal static DailyGuide Create(TimeProvider? clock = null) => new(TestTemplates.Catalog(), Packets(clock), clock ?? TimeProvider.System);
}
