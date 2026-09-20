using System.Buffers.Binary;

namespace Game.Network.Protocol;

public readonly record struct PacketHeader(
    ushort Magic,
    ushort Length,
    ushort Checksum,
    ushort Code,
    int ClientId,
    int Extend1,
    int Extend2)
{
    public const int Size = 20;
    public const int PrefixSize = 4;
    public const ushort ExpectedMagic = 0x71AB;

    public static PacketHeader Read(ReadOnlySpan<byte> packet) =>
        new(
            BinaryPrimitives.ReadUInt16BigEndian(packet),
            BinaryPrimitives.ReadUInt16BigEndian(packet[2..]),
            BinaryPrimitives.ReadUInt16BigEndian(packet[4..]),
            BinaryPrimitives.ReadUInt16BigEndian(packet[6..]),
            BinaryPrimitives.ReadInt32BigEndian(packet[8..]),
            BinaryPrimitives.ReadInt32BigEndian(packet[12..]),
            BinaryPrimitives.ReadInt32BigEndian(packet[16..]));

    // Mirrors Read: writes the full header plus the body in one call, so the caller only needs to
    // allocate Size + body.Length bytes. The checksum (offsets 4-5) is written separately by the
    // caller afterward - it can only be computed once the rest of the packet is in place.
    public static void Write(Span<byte> destination, ushort code, int clientId, ReadOnlySpan<byte> body, int extend1 = 0, int extend2 = 0)
    {
        var length = (ushort)(Size + body.Length);

        BinaryPrimitives.WriteUInt16BigEndian(destination, ExpectedMagic);
        BinaryPrimitives.WriteUInt16BigEndian(destination[2..], length);
        BinaryPrimitives.WriteUInt16BigEndian(destination[6..], code);
        BinaryPrimitives.WriteInt32BigEndian(destination[8..], clientId);
        BinaryPrimitives.WriteInt32BigEndian(destination[12..], extend1);
        BinaryPrimitives.WriteInt32BigEndian(destination[16..], extend2);
        body.CopyTo(destination[Size..]);
    }

    public static ushort ReadMagic(ReadOnlySpan<byte> prefix) =>
        BinaryPrimitives.ReadUInt16BigEndian(prefix);

    // Unsigned on purpose: read as a signed short, every packet above 32767 bytes turns negative
    // and the framing loop misaligns.
    public static ushort ReadLength(ReadOnlySpan<byte> prefix) =>
        BinaryPrimitives.ReadUInt16BigEndian(prefix[2..]);

    // PackageOut.as:51 - starts at 119 and covers [6..end]; bytes 2-5 (length and the checksum
    // itself) stay out of the sum.
    public static ushort ComputeChecksum(ReadOnlySpan<byte> packet)
    {
        var sum = 119;

        for (var i = 6; i < packet.Length; i++)
        {
            sum += packet[i];
        }

        return (ushort)(sum & 0x7F7F);
    }
}
