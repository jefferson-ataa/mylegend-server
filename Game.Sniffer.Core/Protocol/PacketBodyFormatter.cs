using System.Buffers.Binary;
using System.Collections;
using System.Reflection;
using System.Text;
using ProtoBuf;

namespace Game.Sniffer.Core.Protocol;

// Turns a decrypted packet body into a human-readable form. Two paths: a typed decode for the
// opcodes OpcodeCatalog already knows the protobuf message type for, and a generic protobuf
// wire-format walk for everything else - the wire format is self-describing (field number + wire
// type per entry) even without the .proto schema, which is exactly what is missing for most of
// the ~740 opcodes catalogued only by number in Docs/06-opcodes.md.
//
// Both paths are recursive: a length-delimited field that itself parses cleanly as a sequence of
// valid protobuf fields is shown as a nested message rather than a hex blob - this game's proto2
// schema nests messages inside `bytes` fields in several places (e.g. PlayerMsg's embedded
// PlayerOrderMsg), and Docs/10-protos.md documents the extraction process finding exactly that
// pattern by hand. Format() renders everything on one line (console logs, grid preview); the
// exact same parse feeds FormatStructured(), which renders it indented across multiple lines for
// a dedicated detail view.
public static class PacketBodyFormatter
{
    public static string Format(ushort code, ReadOnlySpan<byte> body) =>
        Resolve(code, body) switch
        {
            TypedResult typed => RenderTypedInline(typed.Message),
            TypedFallbackResult fallback => $"{fallback.Reason}\n{RenderGenericInline(fallback.Fields)}",
            GenericResult generic => RenderGenericInline(generic.Fields),
            _ => "(empty)",
        };

    public static string FormatStructured(ushort code, ReadOnlySpan<byte> body) =>
        Resolve(code, body) switch
        {
            TypedResult typed => RenderTypedTree(typed.Message),
            TypedFallbackResult fallback => $"{fallback.Reason}\n{RenderGenericTree(fallback.Fields)}",
            GenericResult generic => RenderGenericTree(generic.Fields),
            _ => "(empty)",
        };

    // Same parse as Format()/FormatStructured(), but returned as a tree of nodes instead of a
    // pre-rendered string - for a UI (Game.Sniffer.Viewer's TreeView) that wants to expand/
    // collapse fields interactively rather than read a flat block of text.
    public static FormattedNode ParseTree(ushort code, ReadOnlySpan<byte> body) =>
        Resolve(code, body) switch
        {
            TypedResult typed => BuildTypedNode(typed.Message.GetType().Name, typed.Message),
            TypedFallbackResult fallback => new FormattedNode(
                "Body",
                null,
                fallback.Reason,
                fallback.Fields.Select(BuildGenericNode).ToList()),
            GenericResult generic => new FormattedNode(
                "Body",
                null,
                generic.Fields.Count == 0 ? "(empty)" : null,
                generic.Fields.Select(BuildGenericNode).ToList()),
            _ => new FormattedNode("Body", null, "(empty)", []),
        };

    private static FormattedNode BuildTypedNode(string name, object message)
    {
        var children = GetProperties(message.GetType())
            .Select(property => BuildTypedValueNode(property.Name, property.GetValue(message)))
            .ToList();

        return new FormattedNode(name, message.GetType().Name, null, children);
    }

    private static FormattedNode BuildTypedValueNode(string name, object? value)
    {
        switch (value)
        {
            case null:
                return new FormattedNode(name, null, "null", []);

            case byte[] bytes:
                return new FormattedNode(name, $"bytes[{bytes.Length}]", FormatHexPreview(bytes), []);

            case string s:
                return new FormattedNode(name, "string", $"\"{s}\"", []);

            case var v when IsProtoMessage(v):
                return BuildTypedNode(name, v);

            case IEnumerable enumerable:
                var items = enumerable.Cast<object?>().ToList();
                var children = items.Select((item, i) => BuildTypedValueNode($"[{i}]", item)).ToList();

                return new FormattedNode(name, $"list[{items.Count}]", items.Count == 0 ? "(empty)" : null, children);

            default:
                return new FormattedNode(name, value.GetType().Name, value.ToString(), []);
        }
    }

    private static FormattedNode BuildGenericNode(GenericField field) => field switch
    {
        VarintField v => new FormattedNode($"#{v.FieldNumber}", "varint", v.Value.ToString(), []),
        Fixed64Field f => new FormattedNode($"#{f.FieldNumber}", "fixed64", $"{f.Value} (0x{f.Value:X16})", []),
        Fixed32Field f => new FormattedNode($"#{f.FieldNumber}", "fixed32", $"{f.Value} (0x{f.Value:X8})", []),
        StringField s => new FormattedNode($"#{s.FieldNumber}", "string", $"\"{s.Value}\"", []),
        BytesField b => new FormattedNode($"#{b.FieldNumber}", $"bytes[{b.Value.Length}]", FormatHexPreview(b.Value), []),
        NestedField n => new FormattedNode(
            $"#{n.FieldNumber}",
            $"message[{n.Fields.Count}]",
            null,
            n.Fields.Select(BuildGenericNode).ToList()),
        TruncatedField t => new FormattedNode("(truncated)", null, t.Reason, []),
        _ => new FormattedNode("?", null, null, []),
    };

    private static ParseResult Resolve(ushort code, ReadOnlySpan<byte> body)
    {
        if (OpcodeCatalog.TryGet(code, out var info) && info.MessageType is { } messageType)
        {
            try
            {
                using var stream = new MemoryStream(body.ToArray());
                var message = Serializer.Deserialize(messageType, stream);

                if (message is not null)
                {
                    return new TypedResult(message);
                }
            }
            catch (Exception ex)
            {
                // Falls back to the generic dump - a schema mismatch (client/server proto drift,
                // see Docs/10-protos.md) must not stop the sniffer from showing something useful.
                return new TypedFallbackResult(
                    $"(typed decode of {messageType.Name} failed: {ex.Message}; showing raw wire format below)",
                    ParseLenient(body, depth: 0));
            }
        }

        return new GenericResult(ParseLenient(body, depth: 0));
    }

    private abstract record ParseResult;

    private sealed record TypedResult(object Message) : ParseResult;

    private sealed record TypedFallbackResult(string Reason, IReadOnlyList<GenericField> Fields) : ParseResult;

    private sealed record GenericResult(IReadOnlyList<GenericField> Fields) : ParseResult;

    // ---- Typed rendering (known opcodes, deserialized via protobuf-net + OpcodeCatalog) ----

    private static string RenderTypedInline(object message)
    {
        var fields = GetProperties(message.GetType())
            .Select(property => $"{property.Name}={RenderTypedValueInline(property.GetValue(message))}");

        return string.Join(", ", fields);
    }

    private static string RenderTypedValueInline(object? value) =>
        value switch
        {
            null => "null",
            byte[] bytes => $"[{bytes.Length} bytes] {FormatHexPreview(bytes)}",
            string s => $"\"{s}\"",
            _ when IsProtoMessage(value) => $"{{{RenderTypedInline(value)}}}",
            IEnumerable enumerable => "[" + string.Join(",", enumerable.Cast<object?>().Select(RenderTypedValueInline)) + "]",
            _ => value.ToString() ?? "null",
        };

    private static string RenderTypedTree(object message)
    {
        var sb = new StringBuilder();
        AppendTypedTree(sb, message, 0);

        return sb.ToString().TrimEnd('\r', '\n');
    }

    private static void AppendTypedTree(StringBuilder sb, object message, int indent)
    {
        foreach (var property in GetProperties(message.GetType()))
        {
            AppendTypedValueTree(sb, property.Name, property.GetValue(message), indent);
        }
    }

    private static void AppendTypedValueTree(StringBuilder sb, string name, object? value, int indent)
    {
        var pad = new string(' ', indent);

        switch (value)
        {
            case null:
                sb.AppendLine($"{pad}{name} = null");
                break;

            case byte[] bytes:
                sb.AppendLine($"{pad}{name} = [{bytes.Length} bytes] {FormatHexPreview(bytes)}");
                break;

            case string s:
                sb.AppendLine($"{pad}{name} = \"{s}\"");
                break;

            case var v when IsProtoMessage(v):
                sb.AppendLine($"{pad}{name}:");
                AppendTypedTree(sb, v, indent + 2);
                break;

            case IEnumerable enumerable:
                var items = enumerable.Cast<object?>().ToList();
                sb.AppendLine($"{pad}{name} = [{items.Count} item{(items.Count == 1 ? "" : "s")}]");

                for (var i = 0; i < items.Count; i++)
                {
                    AppendTypedValueTree(sb, $"[{i}]", items[i], indent + 2);
                }

                break;

            default:
                sb.AppendLine($"{pad}{name} = {value}");
                break;
        }
    }

    private static IEnumerable<PropertyInfo> GetProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0);

    // A nested protobuf-net message-typed property (as opposed to a primitive, string, or
    // repeated/bytes field) recurses instead of just calling ToString() on it.
    private static bool IsProtoMessage(object value) =>
        value is not string and not IEnumerable &&
        value.GetType().GetCustomAttribute<ProtoContractAttribute>() is not null;

    // ---- Generic wire-format rendering (unknown opcodes, or a typed decode that failed) ----

    private const int MaxNestingDepth = 6;
    private const int MaxHexBytes = 64;

    private abstract record GenericField(int FieldNumber);

    private sealed record VarintField(int FieldNumber, ulong Value) : GenericField(FieldNumber);

    private sealed record Fixed64Field(int FieldNumber, ulong Value) : GenericField(FieldNumber);

    private sealed record Fixed32Field(int FieldNumber, uint Value) : GenericField(FieldNumber);

    private sealed record StringField(int FieldNumber, string Value) : GenericField(FieldNumber);

    private sealed record BytesField(int FieldNumber, byte[] Value) : GenericField(FieldNumber);

    private sealed record NestedField(int FieldNumber, IReadOnlyList<GenericField> Fields) : GenericField(FieldNumber);

    private sealed record TruncatedField(string Reason) : GenericField(-1);

    // Lenient: used for the actual packet body, which must always render *something* even if it
    // is malformed or was cut off - partial results plus a TruncatedField marker, never null.
    private static List<GenericField> ParseLenient(ReadOnlySpan<byte> body, int depth) =>
        ParseFields(body, depth, strict: false)!;

    // Strict: used to test whether a length-delimited field is plausibly a nested message - any
    // anomaly (truncation, invalid field number, unsupported wire type) rejects it outright (null),
    // and the field falls back to being shown as text/bytes instead.
    private static List<GenericField>? TryParseStrict(ReadOnlySpan<byte> body, int depth) =>
        ParseFields(body, depth, strict: true);

    private static List<GenericField>? ParseFields(ReadOnlySpan<byte> body, int depth, bool strict)
    {
        var fields = new List<GenericField>();
        var offset = 0;

        while (offset < body.Length)
        {
            if (!TryReadVarint(body, ref offset, out var tag))
            {
                return Fail(fields, "truncated tag", strict);
            }

            var fieldNumber = (int)(tag >> 3);
            var wireType = (int)(tag & 0x7);

            if (fieldNumber == 0)
            {
                return Fail(fields, $"invalid field number 0 at offset {offset}", strict);
            }

            switch (wireType)
            {
                case 0: // varint
                {
                    if (!TryReadVarint(body, ref offset, out var value))
                    {
                        return Fail(fields, $"truncated varint for field #{fieldNumber}", strict);
                    }

                    fields.Add(new VarintField(fieldNumber, value));
                    break;
                }

                case 1: // fixed64
                {
                    if (offset + 8 > body.Length)
                    {
                        return Fail(fields, $"truncated fixed64 for field #{fieldNumber}", strict);
                    }

                    fields.Add(new Fixed64Field(fieldNumber, BinaryPrimitives.ReadUInt64LittleEndian(body.Slice(offset, 8))));
                    offset += 8;
                    break;
                }

                case 2: // length-delimited
                {
                    if (!TryReadVarint(body, ref offset, out var length) || offset + (int)length > body.Length)
                    {
                        return Fail(fields, $"truncated length-delimited field #{fieldNumber}", strict);
                    }

                    var slice = body.Slice(offset, (int)length);
                    offset += (int)length;

                    fields.Add(ClassifyLengthDelimited(fieldNumber, slice, depth));
                    break;
                }

                case 5: // fixed32
                {
                    if (offset + 4 > body.Length)
                    {
                        return Fail(fields, $"truncated fixed32 for field #{fieldNumber}", strict);
                    }

                    fields.Add(new Fixed32Field(fieldNumber, BinaryPrimitives.ReadUInt32LittleEndian(body.Slice(offset, 4))));
                    offset += 4;
                    break;
                }

                default:
                    return Fail(fields, $"unsupported wire type {wireType} for field #{fieldNumber}", strict);
            }
        }

        return fields;
    }

    private static List<GenericField>? Fail(List<GenericField> partial, string reason, bool strict)
    {
        if (strict)
        {
            return null;
        }

        partial.Add(new TruncatedField(reason));
        return partial;
    }

    private static GenericField ClassifyLengthDelimited(int fieldNumber, ReadOnlySpan<byte> slice, int depth)
    {
        // Text first: a short field that happens to also parse as a tiny "nested message" (e.g.
        // two printable ASCII bytes can look like a valid one-field varint message) is virtually
        // always just a string in practice. A genuine embedded sub-message mixes in binary tag/
        // length bytes that are not printable, so it never reaches this branch to begin with.
        if (LooksLikePrintableText(slice))
        {
            return new StringField(fieldNumber, Encoding.UTF8.GetString(slice));
        }

        if (depth < MaxNestingDepth && slice.Length > 0 &&
            TryParseStrict(slice, depth + 1) is { Count: > 0 } nested)
        {
            return new NestedField(fieldNumber, nested);
        }

        return new BytesField(fieldNumber, slice.ToArray());
    }

    private static string RenderGenericInline(IReadOnlyList<GenericField>? fields)
    {
        if (fields is not { Count: > 0 })
        {
            return "(empty)";
        }

        return string.Join(" ", fields.Select(RenderGenericFieldInline));
    }

    private static string RenderGenericFieldInline(GenericField field) => field switch
    {
        VarintField v => $"#{v.FieldNumber}:varint={v.Value}",
        Fixed64Field f => $"#{f.FieldNumber}:fixed64={f.Value} (0x{f.Value:X16})",
        Fixed32Field f => $"#{f.FieldNumber}:fixed32={f.Value} (0x{f.Value:X8})",
        StringField s => $"#{s.FieldNumber}:string=\"{s.Value}\"",
        BytesField b => $"#{b.FieldNumber}:bytes[{b.Value.Length}]={FormatHexPreview(b.Value)}",
        NestedField n => $"#{n.FieldNumber}:msg{{{RenderGenericInline(n.Fields)}}}",
        TruncatedField t => $"({t.Reason})",
        _ => "?",
    };

    private static string RenderGenericTree(IReadOnlyList<GenericField>? fields)
    {
        if (fields is not { Count: > 0 })
        {
            return "(empty)";
        }

        var sb = new StringBuilder();

        foreach (var field in fields)
        {
            AppendGenericFieldTree(sb, field, 0);
        }

        return sb.ToString().TrimEnd('\r', '\n');
    }

    private static void AppendGenericFieldTree(StringBuilder sb, GenericField field, int indent)
    {
        var pad = new string(' ', indent);

        switch (field)
        {
            case VarintField v:
                sb.AppendLine($"{pad}#{v.FieldNumber} (varint) = {v.Value}");
                break;

            case Fixed64Field f:
                sb.AppendLine($"{pad}#{f.FieldNumber} (fixed64) = {f.Value} (0x{f.Value:X16})");
                break;

            case Fixed32Field f:
                sb.AppendLine($"{pad}#{f.FieldNumber} (fixed32) = {f.Value} (0x{f.Value:X8})");
                break;

            case StringField s:
                sb.AppendLine($"{pad}#{s.FieldNumber} (string) = \"{s.Value}\"");
                break;

            case BytesField b:
                sb.AppendLine($"{pad}#{b.FieldNumber} (bytes[{b.Value.Length}]) = {FormatHexPreview(b.Value)}");
                break;

            case NestedField n:
                sb.AppendLine($"{pad}#{n.FieldNumber} (message, {n.Fields.Count} field{(n.Fields.Count == 1 ? "" : "s")}):");

                foreach (var child in n.Fields)
                {
                    AppendGenericFieldTree(sb, child, indent + 2);
                }

                break;

            case TruncatedField t:
                sb.AppendLine($"{pad}({t.Reason})");
                break;
        }
    }

    private static string FormatHexPreview(byte[] bytes)
    {
        var truncated = bytes.Length > MaxHexBytes;
        var hex = Convert.ToHexString(truncated ? bytes.AsSpan(0, MaxHexBytes) : bytes);

        return truncated ? $"{hex}...({bytes.Length} bytes total)" : hex;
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

// A single field/property in a decoded packet, ready for a UI to walk into a tree control.
// TypeLabel is a short annotation ("varint", "string", "bytes[12]", the .NET type name for a
// typed message property, ...), not necessarily present for every node (e.g. a nested message's
// own node has no scalar Value, only Children). Leaf nodes have an empty Children list.
public sealed record FormattedNode(string Name, string? TypeLabel, string? Value, IReadOnlyList<FormattedNode> Children)
{
    public bool IsLeaf => Children.Count == 0;
}
