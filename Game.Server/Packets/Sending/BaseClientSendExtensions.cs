using Game.Network.Clients;
using Game.Server.Enums;
using ProtoBuf;

namespace Game.Server.Packets.Sending;

public static class BaseClientSendExtensions
{
    public static Task SendAsync<TMessage>(
        this BaseClient client,
        Opcode opcode,
        TMessage message,
        int clientId = 0,
        int extend1 = 0,
        int extend2 = 0)
    {
        using var stream = new MemoryStream();

        Serializer.Serialize(stream, message);

        return client.SendAsync((ushort)opcode, stream.GetBuffer().AsSpan(0, (int)stream.Length), clientId, extend1, extend2);
    }
}
