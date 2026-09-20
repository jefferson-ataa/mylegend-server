using System.Buffers.Binary;
using com.road.yishi.proto.player;
using Game.Sniffer.Core.Protocol;
using ProtoBuf;

namespace Game.Sniffer.Core.Tests;

public class PacketBodyFormatterTests
{
    // An opcode deliberately absent from OpcodeCatalog, so every test here exercises the generic
    // wire-format path unless a test says otherwise.
    private const ushort UnmappedOpcode = 9999;

    [Fact]
    public void RendersEachWireTypeInline()
    {
        using var stream = new MemoryStream();
        Wire.WriteVarintField(stream, 1, 300);
        Wire.WriteFixed64Field(stream, 2, 0x1122334455667788);
        Wire.WriteLengthDelimitedField(stream, 3, "hi"u8.ToArray());
        Wire.WriteFixed32Field(stream, 4, 0xAABBCCDD);

        var formatted = PacketBodyFormatter.Format(UnmappedOpcode, stream.ToArray());

        var expectedFixed64 = (ulong)0x1122334455667788;
        var expectedFixed32 = (uint)0xAABBCCDD;

        Assert.Equal(
            $"#1:varint=300 #2:fixed64={expectedFixed64} (0x1122334455667788) #3:string=\"hi\" #4:fixed32={expectedFixed32} (0xAABBCCDD)",
            formatted);
    }

    [Fact]
    public void DetectsAndRecursesIntoANestedMessageInline()
    {
        using var inner = new MemoryStream();
        Wire.WriteVarintField(inner, 1, 42);
        Wire.WriteLengthDelimitedField(inner, 2, "Xiaojian"u8.ToArray());

        using var outer = new MemoryStream();
        Wire.WriteLengthDelimitedField(outer, 3, inner.ToArray());

        var flat = PacketBodyFormatter.Format(UnmappedOpcode, outer.ToArray());

        Assert.Equal("#3:msg{#1:varint=42 #2:string=\"Xiaojian\"}", flat);
    }

    [Fact]
    public void RendersANestedMessageAsAnIndentedTree()
    {
        using var inner = new MemoryStream();
        Wire.WriteVarintField(inner, 1, 42);
        Wire.WriteLengthDelimitedField(inner, 2, "Xiaojian"u8.ToArray());

        using var outer = new MemoryStream();
        Wire.WriteLengthDelimitedField(outer, 3, inner.ToArray());

        var tree = PacketBodyFormatter.FormatStructured(UnmappedOpcode, outer.ToArray());

        var expected = string.Join(
            Environment.NewLine,
            "#3 (message, 2 fields):",
            "  #1 (varint) = 42",
            "  #2 (string) = \"Xiaojian\"");

        Assert.Equal(expected, tree);
    }

    [Fact]
    public void DoesNotTreatOpaqueBinaryAsANestedMessage()
    {
        // Starts with a byte whose top 5 bits (the field number) are 0 - not a valid protobuf tag,
        // so this must never be mistaken for a nested message.
        var opaque = new byte[] { 0x00, 0xFF, 0x00, 0xFF, 0x10 };

        using var outer = new MemoryStream();
        Wire.WriteLengthDelimitedField(outer, 1, opaque);

        var flat = PacketBodyFormatter.Format(UnmappedOpcode, outer.ToArray());

        Assert.Equal($"#1:bytes[5]={Convert.ToHexString(opaque)}", flat);
    }

    [Fact]
    public void HandlesATruncatedFieldWithoutThrowing()
    {
        // A tag claiming a varint (wire type 0) with no value byte following it.
        var malformed = new byte[] { 0x08 };

        var formatted = PacketBodyFormatter.Format(UnmappedOpcode, malformed);

        Assert.Contains("truncated varint", formatted);
    }

    [Fact]
    public void StopsRecursingAtTheNestingDepthCapWithoutOverflowing()
    {
        var payload = Wire.BuildVarintField(1, 99);

        // Deeper than any reasonable cap - each level wraps the previous as field #1.
        for (var i = 0; i < 8; i++)
        {
            using var wrap = new MemoryStream();
            Wire.WriteLengthDelimitedField(wrap, 1, payload);
            payload = wrap.ToArray();
        }

        var formatted = PacketBodyFormatter.Format(UnmappedOpcode, payload);

        Assert.False(string.IsNullOrEmpty(formatted));

        var nestedCount = formatted.Split("msg{").Length - 1;
        Assert.True(nestedCount < 8, $"Expected recursion to stop before the full 8 levels, got {nestedCount} nested wrappers in: {formatted}");
    }

    [Fact]
    public void StillDecodesAKnownOpcodeTypedInsteadOfGeneric()
    {
        var message = new LoginReqMsg { PlayerId = 7, Key = "abc", Ekeys = [1, 2, 3, 4, 5, 6, 7, 8] };

        using var stream = new MemoryStream();
        Serializer.Serialize(stream, message);
        var body = stream.ToArray();

        var flat = PacketBodyFormatter.Format(20001, body);

        Assert.Contains("PlayerId=7", flat);
        Assert.Contains("Key=\"abc\"", flat);
        Assert.Contains("Ekeys=[1,2,3,4,5,6,7,8]", flat);

        var tree = PacketBodyFormatter.FormatStructured(20001, body);

        Assert.Contains("PlayerId = 7", tree);
        Assert.Contains("Key = \"abc\"", tree);
        Assert.Contains("Ekeys = [8 items]", tree);
    }

    // Minimal hand-rolled protobuf wire-format writer, used only to build known-good byte
    // sequences for these tests - the code under test only ever decodes, so there is no risk of
    // the test and the implementation sharing (and hiding) the same bug.
    private static class Wire
    {
        public static void WriteVarint(MemoryStream stream, ulong value)
        {
            do
            {
                var b = (byte)(value & 0x7F);
                value >>= 7;

                if (value != 0)
                {
                    b |= 0x80;
                }

                stream.WriteByte(b);
            }
            while (value != 0);
        }

        public static void WriteTag(MemoryStream stream, int fieldNumber, int wireType) =>
            WriteVarint(stream, (ulong)((fieldNumber << 3) | wireType));

        public static void WriteVarintField(MemoryStream stream, int fieldNumber, ulong value)
        {
            WriteTag(stream, fieldNumber, 0);
            WriteVarint(stream, value);
        }

        public static void WriteFixed64Field(MemoryStream stream, int fieldNumber, ulong value)
        {
            WriteTag(stream, fieldNumber, 1);

            Span<byte> buffer = stackalloc byte[8];
            BinaryPrimitives.WriteUInt64LittleEndian(buffer, value);
            stream.Write(buffer);
        }

        public static void WriteFixed32Field(MemoryStream stream, int fieldNumber, uint value)
        {
            WriteTag(stream, fieldNumber, 5);

            Span<byte> buffer = stackalloc byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(buffer, value);
            stream.Write(buffer);
        }

        public static void WriteLengthDelimitedField(MemoryStream stream, int fieldNumber, byte[] payload)
        {
            WriteTag(stream, fieldNumber, 2);
            WriteVarint(stream, (ulong)payload.Length);
            stream.Write(payload);
        }

        public static byte[] BuildVarintField(int fieldNumber, ulong value)
        {
            using var stream = new MemoryStream();
            WriteVarintField(stream, fieldNumber, value);

            return stream.ToArray();
        }
    }
}
