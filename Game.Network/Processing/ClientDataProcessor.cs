using Game.Network.Clients;
using Game.Network.Protocol;
using Microsoft.Extensions.Logging;

namespace Game.Network.Processing;

// Accumulates the bytes handed over by the transport and extracts whole packets from them,
// following the framing algorithm in Docs/03-protocolo-rede.md section 4. One instance per
// connection: it owns both the pending bytes and the receive key state.
public class ClientDataProcessor
{
    public const int MaxPacketSize = 65535;

    private const int MaxResyncDiscardedBytes = 4096;

    private readonly StreamCipher _receiveCipher = new();
    private readonly int _maxBufferSize;

    private byte[] _buffer;
    private int _start;
    private int _end;
    private int _discardedBytes;

    public ClientDataProcessor(ILogger logger, int transportBufferSize)
    {
        Logger = logger;

        _buffer = new byte[transportBufferSize];

        // Not just MaxPacketSize: an incomplete packet of up to MaxPacketSize-1 bytes can still be
        // pending when the next read appends another transportBufferSize bytes on top of it.
        _maxBufferSize = MaxPacketSize + transportBufferSize;
    }

    protected ILogger Logger { get; }

    private int Buffered => _end - _start;

    public void Process(BaseClient client, ReadOnlySpan<byte> data)
    {
        Append(data);

        while (true)
        {
            switch (TryReadPacket(out var header, out var packet))
            {
                case FrameResult.NeedMoreData:
                    return;

                case FrameResult.ProtocolViolation:
                    client.Disconnect();
                    return;

                default:
                    HandlePacket(client, header, packet.AsSpan(PacketHeader.Size));
                    break;
            }
        }
    }

    internal void SetReceiveKey(ReadOnlySpan<byte> key) => _receiveCipher.SetKey(key);

    internal void Append(ReadOnlySpan<byte> data)
    {
        EnsureWritableSpace(data.Length);

        data.CopyTo(_buffer.AsSpan(_end));

        _end += data.Length;
    }

    internal FrameResult TryReadPacket(out PacketHeader header, out byte[] packet)
    {
        header = default;
        packet = [];

        Span<byte> prefix = stackalloc byte[PacketHeader.PrefixSize];

        while (true)
        {
            if (Buffered < PacketHeader.PrefixSize)
            {
                return FrameResult.NeedMoreData;
            }

            // Peeked with a clone so the real key only advances over complete packets. Using the
            // real key here desyncs the stream from the second packet onward.
            _receiveCipher.Clone().Decrypt(_buffer.AsSpan(_start, PacketHeader.PrefixSize), prefix);

            if (PacketHeader.ReadMagic(prefix) != PacketHeader.ExpectedMagic)
            {
                _start++;
                _discardedBytes++;

                if (_discardedBytes > MaxResyncDiscardedBytes)
                {
                    Logger.LogWarning(
                        "Dropping connection after discarding {DiscardedBytes} bytes without finding a valid magic",
                        _discardedBytes);

                    return FrameResult.ProtocolViolation;
                }

                continue;
            }

            var length = PacketHeader.ReadLength(prefix);

            if (length < PacketHeader.Size)
            {
                Logger.LogWarning("Dropping connection after an invalid packet length of {Length}", length);

                return FrameResult.ProtocolViolation;
            }

            if (Buffered < length)
            {
                return FrameResult.NeedMoreData;
            }

            // Never decrypted in place: a partially decrypted incomplete packet left in the
            // accumulation buffer would be an unrecoverable desync.
            packet = new byte[length];

            _receiveCipher.Decrypt(_buffer.AsSpan(_start, length), packet);

            Consume(length);

            _discardedBytes = 0;
            header = PacketHeader.Read(packet);

            var checksum = PacketHeader.ComputeChecksum(packet);

            if (checksum != header.Checksum)
            {
                // Logged rather than dropped: the reference server does not validate inbound
                // checksums, so we observe first before changing the flow.
                Logger.LogWarning(
                    "Checksum mismatch on code {Code}: computed {Computed}, received {Received}",
                    header.Code,
                    checksum,
                    header.Checksum);
            }

            return FrameResult.PacketReady;
        }
    }

    protected virtual void HandlePacket(BaseClient client, in PacketHeader header, ReadOnlySpan<byte> body) =>
        Logger.LogInformation(
            "Received code {Code} ({Length} bytes) from client {ClientId} at {RemoteEndPoint}: {Payload}",
            header.Code,
            header.Length,
            client.Id,
            client.RemoteEndPoint,
            Convert.ToHexString(body));

    private void Consume(int count)
    {
        _start += count;

        if (_start == _end)
        {
            _start = 0;
            _end = 0;
        }
    }

    private void EnsureWritableSpace(int required)
    {
        if (_buffer.Length - _end >= required)
        {
            return;
        }

        Compact();

        if (_buffer.Length - _end >= required)
        {
            return;
        }

        var target = _buffer.Length;

        while (target < _end + required && target < _maxBufferSize)
        {
            target *= 2;
        }

        target = Math.Min(target, _maxBufferSize);

        if (target < _end + required)
        {
            throw new InvalidOperationException(
                $"Receive buffer cannot hold {_end + required} bytes, the limit is {_maxBufferSize}");
        }

        Array.Resize(ref _buffer, target);
    }

    private void Compact()
    {
        if (_start == 0)
        {
            return;
        }

        var buffered = Buffered;

        Buffer.BlockCopy(_buffer, _start, _buffer, 0, buffered);

        _start = 0;
        _end = buffered;
    }
}
