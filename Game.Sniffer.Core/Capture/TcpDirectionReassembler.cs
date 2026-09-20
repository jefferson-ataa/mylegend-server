using Serilog;

namespace Game.Sniffer.Core.Capture;

// Rebuilds one direction of a TCP stream from individually-captured segments. A raw packet
// capture never gives the same guarantee a real socket does: segments can arrive out of order,
// duplicated (retransmission), or with a gap (a segment the capture missed). This is the one
// piece of real TCP-stack logic the sniffer needs, now that it observes traffic passively instead
// of being one endpoint of the connection (see Docs/03-protocolo-rede.md for the app-layer
// framing this feeds into, which assumes an in-order byte stream).
public sealed class TcpDirectionReassembler(string label, Action<byte[], DateTimeOffset> onContiguousBytes, ILogger logger)
{
    // Bounded so a botched capture (missed segment that never arrives) cannot grow this without
    // limit - this is a dev tool, not a hardened TCP stack.
    private const int MaxBufferedSegments = 64;

    private readonly SortedDictionary<uint, (byte[] Payload, DateTimeOffset Timestamp)> _pending = new(SequenceComparer.Instance);

    private uint? _nextSequence;

    public void Observe(uint sequenceNumber, ReadOnlySpan<byte> payload, bool isSyn, DateTimeOffset timestamp)
    {
        if (isSyn)
        {
            // The SYN itself consumes one sequence number; the first byte of data is at seq + 1.
            _nextSequence = unchecked(sequenceNumber + 1);
            return;
        }

        if (payload.IsEmpty)
        {
            return;
        }

        if (_nextSequence is not { } expected)
        {
            // Capture started mid-session (missed the SYN): there is no way to recover whatever
            // came before this segment, so this is the new baseline.
            logger.Warning("[{Label}] First segment observed without a SYN; starting from sequence {Sequence}, earlier bytes are lost", label, sequenceNumber);

            _nextSequence = sequenceNumber;
            expected = sequenceNumber;
        }

        var relative = unchecked((int)(sequenceNumber - expected));

        if (relative < 0)
        {
            // Already delivered - a retransmission, which is normal TCP behavior, not an anomaly.
            return;
        }

        if (relative == 0)
        {
            Deliver(payload.ToArray(), timestamp);
            DrainPending();
            return;
        }

        if (_pending.Count >= MaxBufferedSegments)
        {
            // Drops the one furthest from the gap we're actually waiting on - it's the least
            // likely to become deliverable soon, unlike the segments closer to _nextSequence.
            var furthest = _pending.Keys.Last();

            logger.Warning(
                "[{Label}] Buffered segment limit reached waiting for sequence {Expected}; dropping furthest pending segment {Furthest}",
                label,
                _nextSequence,
                furthest);

            _pending.Remove(furthest);
        }

        _pending[sequenceNumber] = (payload.ToArray(), timestamp);
    }

    private void Deliver(byte[] payload, DateTimeOffset timestamp)
    {
        _nextSequence = unchecked(_nextSequence!.Value + (uint)payload.Length);
        onContiguousBytes(payload, timestamp);
    }

    private void DrainPending()
    {
        while (_pending.Count > 0)
        {
            var first = _pending.First();

            if (unchecked((int)(first.Key - _nextSequence!.Value)) != 0)
            {
                break;
            }

            _pending.Remove(first.Key);
            Deliver(first.Value.Payload, first.Value.Timestamp);
        }
    }

    // SortedDictionary's default uint comparer breaks near wraparound (uint.MaxValue would sort
    // after 0, even though sequence-space it comes right before it). Comparing via the same
    // signed-subtraction trick used in Observe keeps ordering correct across the wrap.
    private sealed class SequenceComparer : IComparer<uint>
    {
        public static readonly SequenceComparer Instance = new();

        public int Compare(uint x, uint y) => unchecked((int)(x - y));
    }
}
