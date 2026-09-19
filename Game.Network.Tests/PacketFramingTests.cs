using System.Buffers.Binary;
using Game.Network.Processing;
using Game.Network.Protocol;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Network.Tests;

public class PacketFramingTests
{
    private const int TransportBufferSize = 4096;

    // Produced by the PowerShell reference implementation in Examples/TcpServer.ps1
    // (New-Package + Protect-Bytes), two packets sharing one key state.
    private const string ReferenceCipherStream =
        "DF137E606DE27BC540169E0F218EF964334B0FC38C917EBE3A3633245ABCBC3F5EB1293E9C6CEF51B2C202";

    private const string ReferencePlainPacket1 = "71AB0017024A4E21000003E9000000000000000008E907";
    private const string ReferencePlainPacket2 = "71AB001401232020000003E90000000000000000";

    [Fact]
    public void FramesEveryPacketRegardlessOfChunkBoundaries()
    {
        var first = BuildPacket(1001, [0x01, 0x02]);
        var second = BuildPacket(20001, CreateBody(50));
        var third = BuildPacket(8224, []);
        var stream = EncryptStream(first, second, third);

        for (var split = 0; split <= stream.Length; split++)
        {
            var processor = CreateProcessor();

            processor.Append(stream.AsSpan(0, split));
            var packets = Drain(processor);

            processor.Append(stream.AsSpan(split));
            packets.AddRange(Drain(processor));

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

        var processor = CreateProcessor();
        var packets = new List<byte[]>();

        foreach (var value in stream)
        {
            processor.Append([value]);
            packets.AddRange(Drain(processor));
        }

        Assert.Equal([first, second], packets);
    }

    [Fact]
    public void DecryptsTheReferenceImplementationStream()
    {
        var processor = CreateProcessor();

        processor.Append(Convert.FromHexString(ReferenceCipherStream));

        var packets = Drain(processor);

        Assert.Equal(2, packets.Count);
        Assert.Equal(Convert.FromHexString(ReferencePlainPacket1), packets[0]);
        Assert.Equal(Convert.FromHexString(ReferencePlainPacket2), packets[1]);

        Assert.Equal(20001, PacketHeader.Read(packets[0]).Code);
        Assert.Equal(1001, PacketHeader.Read(packets[0]).ClientId);
        Assert.Equal(8224, PacketHeader.Read(packets[1]).Code);
    }

    [Fact]
    public void KeyStateCarriesAcrossPacketsSoTheSecondDiffersStandalone()
    {
        var packet = BuildPacket(1001, [0x01, 0x02, 0x03]);
        var coalesced = EncryptStream(packet, packet);

        var firstHalf = coalesced.AsSpan(0, packet.Length).ToArray();
        var secondHalf = coalesced.AsSpan(packet.Length).ToArray();

        Assert.NotEqual(firstHalf, secondHalf);

        var processor = CreateProcessor();
        processor.Append(coalesced);

        Assert.Equal([packet, packet], Drain(processor));
    }

    [Fact]
    public void FramesPacketLargerThan256Bytes()
    {
        // Above 256 bytes the `^ i` key update starts truncating, so a wrong port shows up here.
        var packet = BuildPacket(1001, CreateBody(300));

        var processor = CreateProcessor();
        processor.Append(EncryptStream(packet));

        Assert.Equal([packet], Drain(processor));
    }

    [Fact]
    public void GrowsTheBufferForAPacketLargerThanTheTransportBuffer()
    {
        // 40020 bytes total: also proves length is read unsigned, since it is above 32767.
        var packet = BuildPacket(1001, CreateBody(40_000));
        var stream = EncryptStream(packet);

        Assert.True(packet.Length > short.MaxValue);

        var processor = CreateProcessor();
        var packets = new List<byte[]>();

        for (var offset = 0; offset < stream.Length; offset += TransportBufferSize)
        {
            var count = Math.Min(TransportBufferSize, stream.Length - offset);

            processor.Append(stream.AsSpan(offset, count));
            packets.AddRange(Drain(processor));
        }

        Assert.Equal([packet], packets);
    }

    [Fact]
    public void ReportsAProtocolViolationForALengthBelowTheHeaderSize()
    {
        var malformed = new byte[PacketHeader.Size];
        BinaryPrimitives.WriteUInt16BigEndian(malformed, PacketHeader.ExpectedMagic);
        BinaryPrimitives.WriteUInt16BigEndian(malformed.AsSpan(2), 5);

        var processor = CreateProcessor();
        processor.Append(EncryptStream(malformed));

        Assert.Equal(FrameResult.ProtocolViolation, processor.TryReadPacket(out _, out _));
    }

    [Fact]
    public void ReportsAProtocolViolationOnceTheResyncLimitIsExhausted()
    {
        var processor = CreateProcessor();

        processor.Append(new byte[5000]);

        Assert.Equal(FrameResult.ProtocolViolation, processor.TryReadPacket(out _, out _));
    }

    [Fact]
    public void EncryptDecryptRoundTripsAcrossPackets()
    {
        var sender = new StreamCipher();
        var receiver = new StreamCipher();

        foreach (var size in (int[])[1, 7, 8, 9, 255, 256, 257, 1024])
        {
            var plain = CreateBody(size);
            var cipher = new byte[size];
            var roundTripped = new byte[size];

            sender.Encrypt(plain, cipher);
            receiver.Decrypt(cipher, roundTripped);

            Assert.Equal(plain, roundTripped);
        }
    }

    [Fact]
    public void CloningTheCipherDoesNotAdvanceTheOriginal()
    {
        var cipher = new StreamCipher();
        var payload = CreateBody(64);
        var encrypted = new byte[payload.Length];

        cipher.Encrypt(payload, encrypted);

        var receiver = new StreamCipher();
        var peeked = new byte[4];
        var decrypted = new byte[payload.Length];

        receiver.Clone().Decrypt(encrypted.AsSpan(0, 4), peeked);
        receiver.Decrypt(encrypted, decrypted);

        Assert.Equal(payload, decrypted);
    }

    private static ClientDataProcessor CreateProcessor() =>
        new(NullLogger.Instance, TransportBufferSize);

    private static List<byte[]> Drain(ClientDataProcessor processor)
    {
        var packets = new List<byte[]>();

        while (processor.TryReadPacket(out _, out var packet) == FrameResult.PacketReady)
        {
            packets.Add(packet);
        }

        return packets;
    }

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
