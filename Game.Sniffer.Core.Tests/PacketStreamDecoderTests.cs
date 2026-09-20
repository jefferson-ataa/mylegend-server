using System.Buffers.Binary;
using Game.Network.Protocol;
using Game.Sniffer.Core.Protocol;
using Serilog;

namespace Game.Sniffer.Core.Tests;

public class PacketStreamDecoderTests
{
    // Same reference vectors as Game.Network.Tests/PacketFramingTests.cs (produced by
    // Examples/TcpServer.ps1), so both the production decoder and this shadow decoder are proven
    // against the same known-good bytes.
    private const string ReferenceCipherStream =
        "DF137E606DE27BC540169E0F218EF964334B0FC38C917EBE3A3633245ABCBC3F5EB1293E9C6CEF51B2C202";

    private const string ReferencePlainPacket1 = "71AB0017024A4E21000003E9000000000000000008E907";
    private const string ReferencePlainPacket2 = "71AB001401232020000003E90000000000000000";

    // Timestamp value is irrelevant to what these tests check - fixed so nothing depends on wall clock.
    private static readonly DateTimeOffset Timestamp = DateTimeOffset.UnixEpoch;

    [Fact]
    public void FramesEveryPacketRegardlessOfChunkBoundaries()
    {
        var first = BuildPacket(1001, [0x01, 0x02]);
        var second = BuildPacket(20001, CreateBody(50));
        var third = BuildPacket(8224, []);
        var stream = EncryptStream(first, second, third);

        for (var split = 0; split <= stream.Length; split++)
        {
            var decoder = CreateDecoder();
            var packets = new List<byte[]>();
            decoder.PacketDecoded += decoded => packets.Add(decoded.Packet);

            decoder.Feed(stream.AsSpan(0, split), Timestamp);
            decoder.Feed(stream.AsSpan(split), Timestamp);

            Assert.Equal(3, packets.Count);
            Assert.Equal(first, packets[0]);
            Assert.Equal(second, packets[1]);
            Assert.Equal(third, packets[2]);
        }
    }

    [Fact]
    public void ByteByByteDeliveryMatchesASingleChunk()
    {
        var first = BuildPacket(1001, [0xAA, 0xBB, 0xCC]);
        var second = BuildPacket(8224, CreateBody(17));
        var stream = EncryptStream(first, second);

        var decoder = CreateDecoder();
        var packets = new List<byte[]>();
        decoder.PacketDecoded += decoded => packets.Add(decoded.Packet);

        foreach (var value in stream)
        {
            decoder.Feed([value], Timestamp);
        }

        Assert.Equal([first, second], packets);
    }

    [Fact]
    public void DecryptsTheReferenceImplementationStream()
    {
        var decoder = CreateDecoder();
        var packets = new List<(PacketHeader Header, byte[] Packet)>();
        decoder.PacketDecoded += decoded => packets.Add((decoded.Header, decoded.Packet));

        decoder.Feed(Convert.FromHexString(ReferenceCipherStream), Timestamp);

        Assert.Equal(2, packets.Count);
        Assert.Equal(Convert.FromHexString(ReferencePlainPacket1), packets[0].Packet);
        Assert.Equal(Convert.FromHexString(ReferencePlainPacket2), packets[1].Packet);
        Assert.Equal((ushort)20001, packets[0].Header.Code);
        Assert.Equal((ushort)8224, packets[1].Header.Code);
    }

    [Fact]
    public void SetKeyOnlyAffectsPacketsDecodedAfterwards()
    {
        var newKey = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var firstPacket = BuildPacket(1001, [0x01, 0x02, 0x03]);
        var secondPacket = BuildPacket(1001, [0x04, 0x05, 0x06]);

        var firstCipher = new StreamCipher();
        var firstEncrypted = new byte[firstPacket.Length];
        firstCipher.Encrypt(firstPacket, firstEncrypted);

        var secondCipher = new StreamCipher();
        secondCipher.SetKey(newKey);
        var secondEncrypted = new byte[secondPacket.Length];
        secondCipher.Encrypt(secondPacket, secondEncrypted);

        var decoder = CreateDecoder();
        var packets = new List<byte[]>();
        decoder.PacketDecoded += decoded => packets.Add(decoded.Packet);

        decoder.Feed(firstEncrypted, Timestamp);
        decoder.SetKey(newKey);
        decoder.Feed(secondEncrypted, Timestamp);

        Assert.Equal([firstPacket, secondPacket], packets);
    }

    [Fact]
    public void StopsDecodingAfterAProtocolViolationWithoutThrowing()
    {
        var decoder = CreateDecoder();
        var packets = new List<byte[]>();
        decoder.PacketDecoded += decoded => packets.Add(decoded.Packet);

        decoder.Feed(new byte[5000], Timestamp);

        Assert.Empty(packets);
    }

    private static PacketStreamDecoder CreateDecoder() => new("test", new LoggerConfiguration().CreateLogger());

    private static byte[] EncryptStream(params byte[][] packets)
    {
        var cipher = new StreamCipher();
        var stream = new List<byte>();

        foreach (var packet in packets)
        {
            var encrypted = new byte[packet.Length];

            cipher.Encrypt(packet, encrypted);
            stream.AddRange(encrypted);
        }

        return [.. stream];
    }

    private static byte[] BuildPacket(ushort code, byte[] body)
    {
        var length = PacketHeader.Size + body.Length;
        var packet = new byte[length];

        BinaryPrimitives.WriteUInt16BigEndian(packet, PacketHeader.ExpectedMagic);
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(2), (ushort)length);
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(6), code);
        BinaryPrimitives.WriteInt32BigEndian(packet.AsSpan(8), 1001);
        body.CopyTo(packet.AsSpan(PacketHeader.Size));

        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(4), PacketHeader.ComputeChecksum(packet));

        return packet;
    }

    private static byte[] CreateBody(int size)
    {
        var body = new byte[size];

        for (var i = 0; i < size; i++)
        {
            body[i] = (byte)(i * 7 + 3);
        }

        return body;
    }
}
