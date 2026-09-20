using System.Reflection;
using Game.Network.Protocol;
using Game.Server.Packets.Fake;
using ProtoBuf;

namespace Game.Server.Packets.Dispatch;

// Not Action<GameClient, ...>: ReadOnlySpan<byte> is a ref struct and cannot be a generic type
// argument, so a dedicated delegate is required instead of a BCL generic one.
internal delegate void PacketDispatcher(GameClient client, in PacketHeader header, ReadOnlySpan<byte> body);

internal static class PacketHandlerRegistry
{
    private static readonly IReadOnlyDictionary<ushort, PacketDispatcher> Dispatchers =
        Build(typeof(PacketHandlerRegistry).Assembly.GetTypes(), FakeModeSettings.Enabled);

    internal static bool TryDispatch(GameClient client, in PacketHeader header, ReadOnlySpan<byte> body)
    {
        if (!Dispatchers.TryGetValue(header.Code, out var dispatcher))
        {
            return false;
        }

        dispatcher(client, header, body);

        return true;
    }

    // Takes the candidate types and the fake-mode flag as parameters, rather than reading the
    // assembly/environment itself, so tests can exercise the duplicate/malformed-handler and
    // fake-override failure paths against a small fixture set without adding broken types to the
    // real Game.Server assembly - that would throw from the static field initializer above and
    // break every other test that touches this class.
    internal static IReadOnlyDictionary<ushort, PacketDispatcher> Build(IEnumerable<Type> candidateTypes, bool fakeModeEnabled)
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

                // Intentionally overwrites a real [Packet] handler for the same opcode, if one
                // exists - that is the whole point of fake mode. Only a second FAKE handler
                // claiming the same code is treated as a mistake and throws above.
                dispatchers[code] = dispatcher;
            }
        }

        return dispatchers;
    }

    // Reflection here runs once per handler type, at registry construction - the returned
    // delegate is a direct call for every packet afterward, with no further reflection cost.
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
        var handler = Activator.CreateInstance(handlerType)!;
        var factory = typeof(PacketHandlerRegistry)
            .GetMethod(nameof(CreateTypedDispatcher), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(messageType);

        return (PacketDispatcher)factory.Invoke(null, [handler])!;
    }

    private static PacketDispatcher CreateTypedDispatcher<TMessage>(object handler)
    {
        var typedHandler = (IPacketHandler<TMessage>)handler;

        // Parameters spelled out because a lambda cannot infer one carrying the `in` modifier.
        return (GameClient client, in PacketHeader header, ReadOnlySpan<byte> body) =>
            typedHandler.Handle(client, header, Serializer.Deserialize<TMessage>(body));
    }
}
