using Game.Server.Network;
using System.Reflection;
using Game.Network.Protocol;
using Game.Server.Packets.Fake;
using Microsoft.Extensions.DependencyInjection;
using ProtoBuf;

namespace Game.Server.Packets.Dispatch;

internal delegate ValueTask PacketDispatcher(IServiceProvider services, GameClient client, PacketHeader header, ReadOnlyMemory<byte> body);

public sealed class PacketHandlerRegistry
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly Dictionary<ushort, PacketDispatcher> _dispatchers;

    public PacketHandlerRegistry(IServiceScopeFactory scopeFactory, FakeModeSettings fakeMode)
        : this(scopeFactory, typeof(PacketHandlerRegistry).Assembly.GetTypes(), fakeMode.Enabled)
    {
    }

    internal PacketHandlerRegistry(IServiceScopeFactory scopeFactory, IEnumerable<Type> candidateTypes, bool fakeModeEnabled)
    {
        _scopeFactory = scopeFactory;
        _dispatchers = Build(candidateTypes, fakeModeEnabled);
    }

    public IReadOnlyCollection<ushort> RegisteredCodes => _dispatchers.Keys;

    public async ValueTask<bool> TryDispatchAsync(GameClient client, PacketHeader header, ReadOnlyMemory<byte> body)
    {
        if (!_dispatchers.TryGetValue(header.Code, out var dispatcher))
        {
            return false;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();

        await dispatcher(scope.ServiceProvider, client, header, body);

        return true;
    }

    private static Dictionary<ushort, PacketDispatcher> Build(IEnumerable<Type> candidateTypes, bool fakeModeEnabled)
    {
        var types = candidateTypes as ICollection<Type> ?? candidateTypes.ToArray();
        var dispatchers = new Dictionary<ushort, PacketDispatcher>();

        foreach (var (code, dispatcher) in DiscoverHandlers<PacketAttribute>(types, attribute => attribute.Code))
        {
            if (!dispatchers.TryAdd(code, dispatcher))
            {
                throw new InvalidOperationException($"Duplicate packet handler for code {code}");
            }
        }

        if (fakeModeEnabled)
        {
            var fakeCodes = new HashSet<ushort>();

            foreach (var (code, dispatcher) in DiscoverHandlers<FakePacketAttribute>(types, attribute => attribute.Code))
            {
                if (!fakeCodes.Add(code))
                {
                    throw new InvalidOperationException($"Duplicate fake packet handler for code {code}");
                }

                dispatchers[code] = dispatcher;
            }
        }

        return dispatchers;
    }

    private static IEnumerable<(ushort Code, PacketDispatcher Dispatcher)> DiscoverHandlers<TAttribute>(
        IEnumerable<Type> candidateTypes,
        Func<TAttribute, ushort> getCode)
        where TAttribute : Attribute
    {
        foreach (var handlerType in candidateTypes)
        {
            if (handlerType is not { IsAbstract: false, IsClass: true })
            {
                continue;
            }

            var attribute = handlerType.GetCustomAttribute<TAttribute>();

            if (attribute is null)
            {
                continue;
            }

            var handlerInterfaces = handlerType.GetInterfaces()
                .Where(candidate => candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IPacketHandler<>))
                .ToArray();

            if (handlerInterfaces.Length != 1)
            {
                throw new InvalidOperationException(
                    $"{handlerType.Name} has [{typeof(TAttribute).Name}] but must implement exactly one IPacketHandler<T>, found {handlerInterfaces.Length}");
            }

            yield return (getCode(attribute), CreateDispatcher(handlerType, handlerInterfaces[0].GetGenericArguments()[0]));
        }
    }

    private static PacketDispatcher CreateDispatcher(Type handlerType, Type messageType)
    {
        var factory = typeof(PacketHandlerRegistry)
            .GetMethod(nameof(CreateTypedDispatcher), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(messageType);

        return (PacketDispatcher)factory.Invoke(null, [handlerType])!;
    }

    private static PacketDispatcher CreateTypedDispatcher<TMessage>(Type handlerType)
    {
        var createHandler = ActivatorUtilities.CreateFactory(handlerType, Type.EmptyTypes);

        return (services, client, header, body) =>
        {
            var message = Serializer.Deserialize<TMessage>(body.Span);
            var handler = (IPacketHandler<TMessage>)createHandler(services, null);

            return handler.HandleAsync(client, header, message);
        };
    }
}
