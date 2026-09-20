using Game.Network.Protocol;
using Serilog;

namespace Game.Sniffer.Core.Protocol;

// One fully framed packet, still including its 20-byte header (PacketHeader.Size) - callers slice
// the body themselves, same as before this carried less context. ChecksumOk is computed once here
// rather than recomputed by every consumer, since TryReadPacket already has to compute it to
// decide whether to warn.
public readonly record struct DecodedPacket(PacketHeader Header, byte[] Packet, DateTimeOffset Timestamp, bool ChecksumOk);

// Decode-only twin of Game.Network.Processing.ClientDataProcessor's framing algorithm
// (Docs/03-protocolo-rede.md section 4). Not reused directly: ClientDataProcessor is coupled to
// BaseClient (it calls client.Disconnect() and HandlePacket(client, ...)), which does not fit a
// passive decoder that mirrors bytes already owned by a relay - it never owns the connection and
// must never be able to affect it. A framing failure here only stops decoding for this direction;
// it never throws and never touches the relay.
public sealed class PacketStreamDecoder
{
    private const int MaxResyncDiscardedBytes = 4096;

    private readonly string _label;
    private readonly ILogger _logger;
    private readonly StreamCipher _cipher = new();

    // SetKey (called from the client->server pump, right after decoding LoginReqMsg) and Feed
    // (called from this decoder's own pump task) can otherwise race on _cipher/_buffer: nothing
    // in the protocol prevents the server from sending something concurrently with the client's
    // rekey. The actual relayed bytes never go through this lock - only this shadow decode does.
    // A plain object (Monitor-based `lock`) rather than the newer System.Threading.Lock: the
    // rekey handler below calls SetKey on *this same* decoder reentrantly, from inside Feed's own
    // lock, on the same thread - Monitor allows that; Lock does not.
    private readonly object _lock = new();

    private byte[] _buffer = new byte[4096];
    private int _start;
    private int _end;
    private int _discardedBytes;
    private bool _desynced;

    public PacketStreamDecoder(string label, ILogger logger)
    {
        _label = label;
        _logger = logger;
    }

    public event Action<DecodedPacket>? PacketDecoded;

    // Both directions are rekeyed together the moment LoginReqMsg's ekeys are parsed
    // (Docs/04-handshake-login.md section 2) - the caller is responsible for calling this on both
    // decoders at that instant.
    public void SetKey(ReadOnlySpan<byte> key)
    {
        lock (_lock)
        {
            _cipher.SetKey(key);
        }
    }

    // timestamp is the capture time of the bytes being fed - every packet decoded as a result of
    // this call (there can be more than one, if data completes a chunk buffered across several
    // Feed calls) is stamped with it. Not sub-packet accurate, but good enough to order and
    // display captured traffic; see the plan's rationale for not chasing more precision than that.
    public void Feed(ReadOnlySpan<byte> data, DateTimeOffset timestamp)
    {
        // Packets are decoded and dispatched while holding the lock: PacketDecoded's handlers
        // (see TcpSession) call SetKey synchronously on this same decoder for a rekey, and that
        // must land strictly between two packets, never in the middle of decoding one.
        lock (_lock)
        {
            if (_desynced)
            {
                return;
            }

            Append(data);

            while (TryReadPacket(out var header, out var packet, out var checksumOk))
            {
                PacketDecoded?.Invoke(new DecodedPacket(header, packet, timestamp, checksumOk));
            }
        }
    }

    private bool TryReadPacket(out PacketHeader header, out byte[] packet, out bool checksumOk)
    {
        header = default;
        packet = [];
        checksumOk = false;

        Span<byte> prefix = stackalloc byte[PacketHeader.PrefixSize];

        while (true)
        {
            if (_end - _start < PacketHeader.PrefixSize)
            {
                return false;
            }

            // Peeked with a clone so the real key only advances over complete packets - same
            // reasoning as ClientDataProcessor.TryReadPacket.
            _cipher.Clone().Decrypt(_buffer.AsSpan(_start, PacketHeader.PrefixSize), prefix);

            if (PacketHeader.ReadMagic(prefix) != PacketHeader.ExpectedMagic)
            {
                _start++;
                _discardedBytes++;

                if (_discardedBytes > MaxResyncDiscardedBytes)
                {
                    _logger.Warning(
                        "[{Label}] Giving up on this direction after discarding {DiscardedBytes} bytes without finding a valid magic",
                        _label,
                        _discardedBytes);

                    _desynced = true;
                    return false;
                }

                continue;
            }

            var length = PacketHeader.ReadLength(prefix);

            if (length < PacketHeader.Size)
            {
                _logger.Warning("[{Label}] Giving up on this direction after an invalid packet length of {Length}", _label, length);

                _desynced = true;
                return false;
            }

            if (_end - _start < length)
            {
                return false;
            }

            packet = new byte[length];
            _cipher.Decrypt(_buffer.AsSpan(_start, length), packet);

            _start += length;
            _discardedBytes = 0;

            header = PacketHeader.Read(packet);

            var checksum = PacketHeader.ComputeChecksum(packet);
            checksumOk = checksum == header.Checksum;

            if (!checksumOk)
            {
                _logger.Warning(
                    "[{Label}] Checksum mismatch on code {Code}: computed {Computed}, received {Received}",
                    _label,
                    header.Code,
                    checksum,
                    header.Checksum);
            }

            return true;
        }
    }

    private void Append(ReadOnlySpan<byte> data)
    {
        if (_start == _end)
        {
            _start = 0;
            _end = 0;
        }
        else if (_start > 0 && _buffer.Length - _end < data.Length)
        {
            Buffer.BlockCopy(_buffer, _start, _buffer, 0, _end - _start);
            _end -= _start;
            _start = 0;
        }

        var required = _end + data.Length;

        if (_buffer.Length < required)
        {
            var target = _buffer.Length;

            while (target < required)
            {
                target *= 2;
            }

            Array.Resize(ref _buffer, target);
        }

        data.CopyTo(_buffer.AsSpan(_end));
        _end += data.Length;
    }
}
