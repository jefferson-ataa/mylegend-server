using System.Net.Sockets;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Server.Enums;
using Microsoft.Extensions.Logging.Abstractions;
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

    internal static async Task<List<(PacketHeader Header, byte[] Body)>> ReadAsync(NetworkStream stream, byte[] receiveKey, int count)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var decoder = new ClientDataProcessor(NullLogger.Instance, 4096);
        var buffer = new byte[4096];
        var packets = new List<(PacketHeader, byte[])>();

        decoder.SetReceiveKey(receiveKey);

        while (packets.Count < count)
        {
            var bytesRead = await stream.ReadAsync(buffer, timeout.Token);
            Assert.True(bytesRead > 0, $"Connection closed after {packets.Count} of {count} packets");

            decoder.Append(buffer.AsSpan(0, bytesRead));

            while (decoder.TryReadPacket(out var header, out var packet) == FrameResult.PacketReady)
            {
                packets.Add((header, packet[PacketHeader.Size..]));
            }
        }

        return packets;
    }

    internal static byte[] Serialize<TMessage>(TMessage message)
    {
        using var stream = new MemoryStream();

        Serializer.Serialize(stream, message);

        return stream.ToArray();
    }
}
