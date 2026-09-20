using System.Reflection;
using Game.Network.Clients;
using ProtoBuf;

namespace Game.Server.Packets;

// Not Action<BaseClient, ReadOnlySpan<byte>>: ReadOnlySpan<byte> is a ref struct and cannot be a
// generic type argument, so a dedicated delegate is required instead of a BCL generic one.
internal delegate void PacketDispatcher(BaseClient client, ReadOnlySpan<byte> body);

internal static class PacketHandlerRegistry
{
    private static readonly IReadOnlyDictionary<ushort, PacketDispatcher> Dispatchers =
        Build(typeof(PacketHandlerRegistry).Assembly.GetTypes());

    internal static bool TryDispatch(BaseClient client, ushort code, ReadOnlySpan<byte> body)
    {
        if (!Dispatchers.TryGetValue(code, out var dispatcher))
        {
            return false;
        }

        dispatcher(client, body);

        return true;
    }

    // Takes the candidate types as a parameter, rather than reading the assembly itself, so tests
    // can exercise the duplicate/malformed-handler failure paths against a small fixture set
    // without adding broken types to the real Game.Server assembly - that would throw from the
    // static field initializer above and break every other test that touches this class.
    internal static IReadOnlyDictionary<ushort, PacketDispatcher> Build(IEnumerable<Type> candidateTypes)
    {
        var dispatchers = new Dictionary<ushort, PacketDispatcher>();

        foreach (var handlerType in candidateTypes)
        {
            if (handlerType is not { IsAbstract: false, IsClass: true })
            {
                continue;
            }

            var attribute = handlerType.GetCustomAttribute<PacketAttribute>();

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
                    $"{handlerType.Name} has [Packet] but must implement exactly one IPacketHandler<T>, found {handlerInterfaces.Length}");
            }

            var dispatcher = CreateDispatcher(handlerType, handlerInterfaces[0].GetGenericArguments()[0]);

            if (!dispatchers.TryAdd(attribute.Code, dispatcher))
            {
                throw new InvalidOperationException($"Duplicate packet handler for code {attribute.Code}");
            }
        }

        return dispatchers;
    }

    // Reflection here runs once per handler type, at registry construction - the returned
    // delegate is a direct call for every packet afterward, with no further reflection cost.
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

        return (client, body) => typedHandler.Handle(client, Serializer.Deserialize<TMessage>(body));
    }
}
