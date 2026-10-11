using Game.Network.Protocol;
using Game.Server.Packets;
using ProtoBuf;

namespace Game.Server.Tests.TestSupport;

internal static class TestPackets
{
    internal static byte[] Encrypt(StreamCipher cipher, ushort code, byte[] body, int clientId = 0)
    {
        var packet = new byte[PacketHeader.Size + body.Length];

        PacketHeader.Write(packet, code, clientId, body);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(4), PacketHeader.ComputeChecksum(packet));

        var encrypted = new byte[packet.Length];
        cipher.Encrypt(packet, encrypted);

        return encrypted;
    }

    internal static byte[] Encrypt<TMessage>(StreamCipher cipher, Opcode opcode, TMessage message, int clientId = 0) =>
        Encrypt(cipher, (ushort)opcode, Serialize(message), clientId);

    internal static byte[] Serialize<TMessage>(TMessage message)
    {
        using var stream = new MemoryStream();

        Serializer.Serialize(stream, message);

        return stream.ToArray();
    }
}
