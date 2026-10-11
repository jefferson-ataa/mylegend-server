using System.Buffers.Binary;
using System.Net.Sockets;
using Game.Network.Protocol;

namespace Game.Network.Tests;

internal static class TestSupport
{
    internal static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    internal static byte[] EncryptPacket(StreamCipher cipher, ushort code, byte[] body)
    {
        var packet = new byte[PacketHeader.Size + body.Length];

        PacketHeader.Write(packet, code, clientId: 1001, body);
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(4), PacketHeader.ComputeChecksum(packet));

        var encrypted = new byte[packet.Length];
        cipher.Encrypt(packet, encrypted);

        return encrypted;
    }

    internal static async Task<byte[]> ReadToEndAsync(NetworkStream stream)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        using var received = new MemoryStream();
        var buffer = new byte[1024];

        while (true)
        {
            var bytesRead = await stream.ReadAsync(buffer, timeout.Token);

            if (bytesRead == 0)
            {
                return received.ToArray();
            }

            received.Write(buffer, 0, bytesRead);
        }
    }
}
