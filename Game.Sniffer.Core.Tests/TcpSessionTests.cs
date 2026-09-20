using System.Buffers.Binary;
using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Sniffer.Core.Capture;
using ProtoBuf;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace Game.Sniffer.Core.Tests;

// End-to-end through the whole capture-side pipeline (TcpDirectionReassembler ->
// PacketStreamDecoder -> rekey), without any socket or real packet capture involved - a real
// LoginReqMsg is fed in as two out-of-order TCP segments, exactly the kind of thing a raw capture
// can hand back, and the test checks the rekey still lands at the right moment.
public class TcpSessionTests
{
    private static readonly DateTimeOffset Timestamp = DateTimeOffset.UnixEpoch;

    [Fact]
    public void RekeysFromAnOutOfOrderLoginReqMsgAndDecodesTheNextPacketCleanly()
    {
        var sink = new CollectingSink();
        var logger = new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(sink).CreateLogger();
        var session = new TcpSession("test", logger);

        var observed = new List<ObservedPacket>();
        session.PacketObserved += observed.Add;

        var newKey = new byte[] { 11, 22, 33, 44, 55, 66, 77, 88 };
        var loginRequest = BuildLoginReqPacket(newKey);

        var defaultCipher = new StreamCipher();
        var encryptedLoginRequest = new byte[loginRequest.Length];
        defaultCipher.Encrypt(loginRequest, encryptedLoginRequest);

        // Split into two segments and deliver the second one first - the reassembler must buffer
        // it and only hand bytes to the decoder once the gap closes.
        var splitPoint = encryptedLoginRequest.Length / 2;
        const uint baseSequence = 1000;

        session.ObserveClientToServer(baseSequence, [], isSyn: true, Timestamp);
        session.ObserveClientToServer(baseSequence + 1 + (uint)splitPoint, encryptedLoginRequest.AsSpan(splitPoint), isSyn: false, Timestamp);
        session.ObserveClientToServer(baseSequence + 1, encryptedLoginRequest.AsSpan(0, splitPoint), isSyn: false, Timestamp);

        Assert.Contains(sink.Events, e => e.RenderMessage().Contains("Rekeyed both directions"));
        Assert.Contains(observed, p => p.Code == 20001 && p.OpcodeName == "LoginReqMsg" && p.Direction == PacketDirection.ClientToServer);

        var second = BuildPacket(1001, [0xAA, 0xBB]);
        var newKeyCipher = new StreamCipher();
        newKeyCipher.SetKey(newKey);
        var encryptedSecond = new byte[second.Length];
        newKeyCipher.Encrypt(second, encryptedSecond);

        session.ObserveClientToServer(baseSequence + 1 + (uint)encryptedLoginRequest.Length, encryptedSecond, isSyn: false, Timestamp);

        var secondObserved = Assert.Single(observed, p => p.Code == 1001);
        Assert.True(secondObserved.ChecksumOk);
        Assert.Equal(new byte[] { 0xAA, 0xBB }, secondObserved.Body);

        Assert.DoesNotContain(sink.Events, e => e.RenderMessage().Contains("Checksum mismatch"));
        Assert.DoesNotContain(sink.Events, e => e.RenderMessage().Contains("Giving up on this direction"));
    }

    private static byte[] BuildLoginReqPacket(byte[] ekeys)
    {
        var message = new LoginReqMsg
        {
            PlayerId = 0,
            Key = "deadbeef",
            Ekeys = Array.ConvertAll(ekeys, value => (int)value),
        };

        using var bodyStream = new MemoryStream();
        Serializer.Serialize(bodyStream, message);

        return BuildPacket(20001, bodyStream.ToArray());
    }

    private static byte[] BuildPacket(ushort code, byte[] body)
    {
        var length = PacketHeader.Size + body.Length;
        var packet = new byte[length];

        BinaryPrimitives.WriteUInt16BigEndian(packet, PacketHeader.ExpectedMagic);
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(2), (ushort)length);
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(6), code);
        BinaryPrimitives.WriteInt32BigEndian(packet.AsSpan(8), 1001);
        body.CopyTo(packet.AsSpan(PacketHeader.Size));

        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(4), PacketHeader.ComputeChecksum(packet));

        return packet;
    }

    private sealed class CollectingSink : ILogEventSink
    {
        private readonly List<LogEvent> _events = [];

        public IReadOnlyList<LogEvent> Events
        {
            get
            {
                lock (_events)
                {
                    return _events.ToArray();
                }
            }
        }

        public void Emit(LogEvent logEvent)
        {
            lock (_events)
            {
                _events.Add(logEvent);
            }
        }
    }
}
