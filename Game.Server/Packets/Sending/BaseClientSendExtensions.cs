using Game.Network.Clients;
using ProtoBuf;

namespace Game.Server.Packets.Sending;

// Not a dispatch mechanism like PacketHandlerRegistry: on receive, the opcode is only known at
// runtime and has to be mapped to a type via reflection. Here the caller already holds a concrete
// TMessage at compile time, so Serializer.Serialize<TMessage> is an ordinary generic call.
public static class BaseClientSendExtensions
{
    public static Task SendAsync<TMessage>(
        this BaseClient client,
        Opcode opcode,
        TMessage message,
        int clientId = 0,
        int extend1 = 0,
        int extend2 = 0,
        CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();

        Serializer.Serialize(stream, message);

        // GetBuffer() instead of ToArray(): the internal array may be larger than the data written,
        // so the span is trimmed to stream.Length rather than copying into a right-sized array.
        return client.SendAsync((ushort)opcode, stream.GetBuffer().AsSpan(0, (int)stream.Length), clientId, extend1, extend2, cancellationToken);
    }
}
