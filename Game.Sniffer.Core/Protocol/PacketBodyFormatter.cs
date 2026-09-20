using System.Reflection;
using System.Text;
using ProtoBuf;

namespace Game.Sniffer.Core.Protocol;

// Turns a decrypted packet body into a human-readable string for logging. Two paths: a typed
// decode for the opcodes OpcodeCatalog already knows the protobuf message type for, and a generic
// protobuf wire-format walk for everything else - the wire format is self-describing (field
// number + wire type per entry) even without the .proto schema, which is exactly what is missing
// for most of the ~740 opcodes catalogued only by number in Docs/06-opcodes.md.
public static class PacketBodyFormatter
{
    public static string Format(ushort code, ReadOnlySpan<byte> body)
    {
        if (OpcodeCatalog.TryGet(code, out var info) && info.MessageType is { } messageType)
        {
            var typed = TryFormatTyped(messageType, body);

            if (typed is not null)
            {
                return typed;
            }
        }

        return FormatGeneric(body);
    }

    private static string? TryFormatTyped(Type messageType, ReadOnlySpan<byte> body)
    {
        try
        {
            using var stream = new MemoryStream(body.ToArray());
            var message = Serializer.Deserialize(messageType, stream);

            if (message is null)
            {
                return "(empty)";
            }

            var fields = messageType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.GetIndexParameters().Length == 0)
                .Select(property => $"{property.Name}={FormatValue(property.GetValue(message))}");

            return string.Join(", ", fields);
        }
        catch (Exception ex)
        {
            // Falls back to the generic dump - a schema mismatch (client/server proto drift, see
            // Docs/10-protos.md) must not stop the sniffer from showing something useful.
            return $"(typed decode of {messageType.Name} failed: {ex.Message}; showing raw wire format below)\n{FormatGeneric(body)}";
        }
    }

    private static string FormatValue(object? value) =>
        value switch
        {
            null => "null",
            byte[] bytes => $"[{bytes.Length} bytes] {Convert.ToHexString(bytes)}",
            System.Collections.IEnumerable enumerable and not string =>
                "[" + string.Join(",", enumerable.Cast<object?>().Select(FormatValue)) + "]",
            _ => value.ToString() ?? "null",
        };

    private static string FormatGeneric(ReadOnlySpan<byte> body)
    {
        var sb = new StringBuilder();
        var offset = 0;
        var first = true;

        while (offset < body.Length)
        {
            if (!TryReadVarint(body, ref offset, out var tag))
            {
                sb.Append(first ? "" : " ").Append("(truncated tag)");
                break;
            }

            var fieldNumber = tag >> 3;
            var wireType = (int)(tag & 0x7);

            if (!first)
            {
                sb.Append(' ');
            }

            first = false;

            switch (wireType)
            {
                case 0: // varint
                    if (!TryReadVarint(body, ref offset, out var varint))
                    {
                        sb.Append($"#{fieldNumber}:varint(truncated)");
                        offset = body.Length;
                        break;
                    }

                    sb.Append($"#{fieldNumber}:varint={varint}");
                    break;

                case 1: // 64-bit
                    if (offset + 8 > body.Length)
                    {
                        sb.Append($"#{fieldNumber}:fixed64(truncated)");
                        offset = body.Length;
                        break;
                    }

                    sb.Append($"#{fieldNumber}:fixed64=0x{Convert.ToHexString(body.Slice(offset, 8))}");
                    offset += 8;
                    break;

                case 2: // length-delimited
                    if (!TryReadVarint(body, ref offset, out var length) || offset + (int)length > body.Length)
                    {
                        sb.Append($"#{fieldNumber}:bytes(truncated)");
                        offset = body.Length;
                        break;
                    }

                    var slice = body.Slice(offset, (int)length);
                    sb.Append($"#{fieldNumber}:bytes[{length}]={FormatLengthDelimited(slice)}");
                    offset += (int)length;
                    break;

                case 5: // 32-bit
                    if (offset + 4 > body.Length)
                    {
                        sb.Append($"#{fieldNumber}:fixed32(truncated)");
                        offset = body.Length;
                        break;
                    }

                    sb.Append($"#{fieldNumber}:fixed32=0x{Convert.ToHexString(body.Slice(offset, 4))}");
                    offset += 4;
                    break;

                default:
                    sb.Append($"#{fieldNumber}:unknown-wire-type-{wireType}, stopping");
                    offset = body.Length;
                    break;
            }
        }

        return sb.Length == 0 ? "(empty)" : sb.ToString();
    }

    private static string FormatLengthDelimited(ReadOnlySpan<byte> slice)
    {
        if (LooksLikePrintableText(slice))
        {
            return $"\"{Encoding.UTF8.GetString(slice)}\"";
        }

        const int maxHexBytes = 64;
        var truncated = slice.Length > maxHexBytes;
        var hex = Convert.ToHexString(truncated ? slice[..maxHexBytes] : slice);

        return truncated ? $"{hex}...({slice.Length} bytes total)" : hex;
    }

    private static bool LooksLikePrintableText(ReadOnlySpan<byte> slice)
    {
        if (slice.IsEmpty)
        {
            return false;
        }

        foreach (var b in slice)
        {
            if (b is < 0x20 or > 0x7E && b is not (0x09 or 0x0A or 0x0D))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryReadVarint(ReadOnlySpan<byte> body, ref int offset, out ulong value)
    {
        value = 0;
        var shift = 0;

        while (offset < body.Length)
        {
            var b = body[offset++];

            value |= (ulong)(b & 0x7F) << shift;

            if ((b & 0x80) == 0)
            {
                return true;
            }

            shift += 7;

            if (shift >= 64)
            {
                return false;
            }
        }

        return false;
    }
}
