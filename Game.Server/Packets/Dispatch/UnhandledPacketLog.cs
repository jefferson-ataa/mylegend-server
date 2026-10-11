using Game.Network.Protocol;
using Game.Server.Network;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Dispatch;

public sealed class UnhandledPacketLog(ILogger logger)
{
    private readonly Lock _lock = new();
    private readonly Dictionary<ushort, int> _counts = [];
    private readonly List<ushort> _order = [];

    public IReadOnlyList<(ushort Code, int Count)> Snapshot()
    {
        lock (_lock)
        {
            return _order.Select(code => (code, _counts[code])).ToArray();
        }
    }

    public void Record(GameClient client, PacketHeader header, ReadOnlyMemory<byte> body)
    {
        bool first;

        lock (_lock)
        {
            first = !_counts.ContainsKey(header.Code);

            if (first)
            {
                _order.Add(header.Code);
            }

            _counts[header.Code] = _counts.GetValueOrDefault(header.Code) + 1;
        }

        var level = first ? LogLevel.Warning : LogLevel.Debug;

        if (!logger.IsEnabled(level))
        {
            return;
        }

        var description = Describe(header.Code);

        logger.Log(
            level,
            "Unhandled code {Code} {Name} ({Message}) from client {ClientId} (player {PlayerId}), {Length} bytes: {Payload}",
            header.Code,
            description.Name,
            description.Message ?? "no message",
            client.Id,
            client.Player?.PlayerId,
            body.Length,
            Convert.ToHexString(body.Span));
    }

    public void LogSummary(GameClient client)
    {
        var snapshot = Snapshot();

        if (snapshot.Count == 0)
        {
            return;
        }

        logger.LogInformation(
            "Client {ClientId} (player {PlayerId}) sent {CodeCount} unhandled codes: {Summary}",
            client.Id,
            client.Player?.PlayerId,
            snapshot.Count,
            string.Join(", ", snapshot.Select(entry => $"{entry.Code} {Describe(entry.Code).Name} x{entry.Count}")));
    }

    private static OpcodeDescription Describe(ushort code) =>
        OpcodeCatalog.TryGet(code, out var description) ? description : new OpcodeDescription("?", null, null);
}
