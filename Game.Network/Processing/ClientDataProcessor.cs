using Game.Network.Clients;
using Game.Network.Protocol;
using Microsoft.Extensions.Logging;

namespace Game.Network.Processing;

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

        _maxBufferSize = MaxPacketSize + transportBufferSize;
    }

    protected ILogger Logger { get; }

    private int Buffered => _end - _start;

    public async ValueTask ProcessAsync(BaseClient client, ReadOnlyMemory<byte> data)
    {
        Append(data.Span);

        while (client.IsConnected)
        {
            switch (TryReadPacket(out var header, out var packet))
            {
                case FrameResult.NeedMoreData:
                    return;

                case FrameResult.ProtocolViolation:
                    client.Disconnect();
                    return;

                default:
                    await HandlePacketAsync(client, header, packet.AsMemory(PacketHeader.Size));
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

            packet = new byte[length];

            _receiveCipher.Decrypt(_buffer.AsSpan(_start, length), packet);

            Consume(length);

            _discardedBytes = 0;
            header = PacketHeader.Read(packet);

            var checksum = PacketHeader.ComputeChecksum(packet);

            if (checksum != header.Checksum)
            {
                Logger.LogWarning(
                    "Checksum mismatch on code {Code}: computed {Computed}, received {Received}",
                    header.Code,
                    checksum,
                    header.Checksum);
            }

            return FrameResult.PacketReady;
        }
    }

    protected virtual ValueTask HandlePacketAsync(BaseClient client, PacketHeader header, ReadOnlyMemory<byte> body)
    {
        Logger.LogInformation(
            "Received code {Code} ({Length} bytes) from client {ClientId} at {RemoteEndPoint}: {Payload}",
            header.Code,
            header.Length,
            client.Id,
            client.RemoteEndPoint,
            Convert.ToHexString(body.Span));

        return ValueTask.CompletedTask;
    }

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
