using System.Reflection;
using System.Text.Json;

namespace Game.Sniffer.Core.Protocol;

// Opcode -> (name, protobuf message type), loaded at runtime from Data/opcodes.json next to the executable.
//
// That file is GENERATED, not hand-maintained: Examples/mapear-opcodes.js walks the decompiled
// client and pairs every opcode with the message it carries. See Docs/06-opcodes.md for the
// extraction method and Docs/11-ferramentas.md for where it sits in the pipeline.
//
// Two kinds of entry, and the difference matters to callers:
//   - a resolved MessageType  -> PacketBodyFormatter can decode the body into named fields;
//   - Name only               -> the body still falls back to the generic wire-format dump, but
//                                the packet is at least identified instead of showing up as "?".
//
// Names come from the client's own constant tables where it has one (AcceptProtocolType.as for
// server->client, ProtocolType.as for client->server), otherwise from the message name.
//
// Game.Sniffer does not reference Game.Server, so this table is kept independently rather than
// shared with Game.Server/Packets/Opcode.cs.
public static class OpcodeCatalog
{
    public static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "Data", "opcodes.json");

    private static readonly Dictionary<ushort, OpcodeInfo> Entries = Load();

    /// <summary>Every opcode the catalog knows, with or without a decodable body.</summary>
    public static int Count => Entries.Count;

    /// <summary>Opcodes whose body can actually be decoded into a typed message.</summary>
    public static int TypedCount => Entries.Values.Count(e => e.MessageType is not null);

    public static bool TryGet(ushort code, out OpcodeInfo info) => Entries.TryGetValue(code, out info);

    private static Dictionary<ushort, OpcodeInfo> Load()
    {
        var entries = new Dictionary<ushort, OpcodeInfo>();

        if (!File.Exists(FilePath))
        {
            // Better to run with an empty catalog (every packet renders as "?" plus the generic
            // wire dump) than to take the whole sniffer down over a packaging mistake.
            return entries;
        }

        using var stream = File.OpenRead(FilePath);
        using var doc = JsonDocument.Parse(stream);
        if (!doc.RootElement.TryGetProperty("opcodes", out var list)) return entries;

        // The generated type names are those of the classes protogen emits into Game.Proto, so
        // resolve them against that assembly instead of guessing an assembly-qualified string.
        var protoAssembly = typeof(com.road.yishi.proto.player.PlayerMsg).Assembly;

        foreach (var item in list.EnumerateArray())
        {
            if (!item.TryGetProperty("code", out var codeElement)) continue;
            if (!codeElement.TryGetInt32(out var code) || code is < 0 or > ushort.MaxValue) continue;

            var name = item.TryGetProperty("name", out var n) ? n.GetString() : null;
            if (string.IsNullOrWhiteSpace(name)) continue;

            Type? messageType = null;
            if (item.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String)
            {
                // Nested messages arrive as Outer+Inner, which is what GetType expects.
                messageType = protoAssembly.GetType(t.GetString()!, throwOnError: false);
            }

            var direction = item.TryGetProperty("direction", out var d) ? d.GetString() : null;
            var source = item.TryGetProperty("source", out var s) ? s.GetString() : null;
            var constant = item.TryGetProperty("constant", out var c) ? c.GetString() : null;

            entries[(ushort)code] = new OpcodeInfo(name!, messageType, direction, source, constant);
        }

        return entries;
    }
}

/// <param name="Name">Short label for the packet: the message name where there is one, otherwise
/// the client's own constant name.</param>
/// <param name="MessageType">Null when only the name is known; the body then falls back to the
/// generic wire-format dump.</param>
/// <param name="Direction">"send" (client -> server) or "receive" (server -> client).</param>
/// <param name="Source">Where in the decompiled client the mapping came from.</param>
/// <param name="ConstantName">The client's own constant for this opcode (AcceptProtocolType.as /
/// ProtocolType.as), when it has one. Carries protocol intent the message name does not - opcode
/// 8320 is PlayerLuckyMsg by message but C_LUCKY_FRFRESH by constant.</param>
public readonly record struct OpcodeInfo(
    string Name,
    Type? MessageType,
    string? Direction = null,
    string? Source = null,
    string? ConstantName = null);
