using System.Text.Json;

namespace Game.Server.Packets;

public static class OpcodeCatalog
{
    private const string ResourceName = "Game.Server.Packets.opcodes.json";

    private static readonly Dictionary<ushort, OpcodeDescription> Entries = Load();

    public static int Count => Entries.Count;

    public static bool TryGet(ushort code, out OpcodeDescription description) =>
        Entries.TryGetValue(code, out description);

    private static Dictionary<ushort, OpcodeDescription> Load()
    {
        var entries = new Dictionary<ushort, OpcodeDescription>();

        using var stream = typeof(OpcodeCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} not found");

        using var document = JsonDocument.Parse(stream);

        foreach (var item in document.RootElement.GetProperty("opcodes").EnumerateArray())
        {
            if (!item.GetProperty("code").TryGetUInt16(out var code))
            {
                continue;
            }

            entries[code] = new OpcodeDescription(
                ReadString(item, "constant") ?? ReadString(item, "name") ?? code.ToString(),
                ReadString(item, "message"),
                ReadString(item, "direction"));
        }

        return entries;
    }

    private static string? ReadString(JsonElement item, string property) =>
        item.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}

public readonly record struct OpcodeDescription(string Name, string? Message, string? Direction);
