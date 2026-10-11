using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using ProtoBuf;

namespace Game.Server.Packets.Sending;

public static class ProtoPresence
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Members = new();

    public static TMessage MarkAll<TMessage>(TMessage message)
        where TMessage : class
    {
        Mark(message);

        return message;
    }

    private static void Mark(object message)
    {
        foreach (var property in Members.GetOrAdd(message.GetType(), FindMembers))
        {
            var type = property.PropertyType;

            if (typeof(IEnumerable).IsAssignableFrom(type) && type != typeof(string) && type != typeof(byte[]))
            {
                continue;
            }

            var value = property.GetValue(message);

            if (type == typeof(byte[]))
            {
                property.SetValue(message, value ?? Array.Empty<byte>());
            }
            else if (type.GetCustomAttribute<ProtoContractAttribute>() is not null)
            {
                var nested = value ?? Activator.CreateInstance(type)!;

                Mark(nested);
                property.SetValue(message, nested);
            }
            else
            {
                property.SetValue(message, value);
            }
        }
    }

    private static PropertyInfo[] FindMembers(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanWrite && property.GetCustomAttribute<ProtoMemberAttribute>() is not null)
            .ToArray();
}
