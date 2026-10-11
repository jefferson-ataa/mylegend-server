using Game.Server.Packets.Dispatch;
using Game.Server.Packets.Fake;
using Game.Server.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace Game.Server.Tests.TestSupport;

internal static class TestServices
{
    internal static ServiceProvider Create() =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton<FixtureDependency>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

    internal static PacketHandlerRegistry CreateRegistry(IServiceProvider? services = null, bool fakeModeEnabled = false) =>
        new((services ?? Create()).GetRequiredService<IServiceScopeFactory>(), new FakeModeSettings(fakeModeEnabled));

    internal static PacketHandlerRegistry CreateRegistry(IServiceProvider services, IEnumerable<Type> candidateTypes, bool fakeModeEnabled = false) =>
        new(services.GetRequiredService<IServiceScopeFactory>(), candidateTypes, fakeModeEnabled);
}
