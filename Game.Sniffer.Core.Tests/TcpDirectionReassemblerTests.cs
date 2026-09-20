using Game.Sniffer.Core.Capture;
using Serilog;

namespace Game.Sniffer.Core.Tests;

public class TcpDirectionReassemblerTests
{
    // Timestamp value is irrelevant to what these tests check - fixed so nothing depends on wall clock.
    private static readonly DateTimeOffset Timestamp = DateTimeOffset.UnixEpoch;

    [Fact]
    public void DeliversInOrderSegmentsImmediately()
    {
        var delivered = new List<byte[]>();
        var reassembler = CreateReassembler(delivered);

        reassembler.Observe(1000, [], isSyn: true, Timestamp);
        reassembler.Observe(1001, [0x01, 0x02], isSyn: false, Timestamp);
        reassembler.Observe(1003, [0x03, 0x04], isSyn: false, Timestamp);

        Assert.Equal([new byte[] { 0x01, 0x02 }, new byte[] { 0x03, 0x04 }], delivered);
    }

    [Fact]
    public void BuffersAnOutOfOrderSegmentAndDrainsOnceTheGapCloses()
    {
        var delivered = new List<byte[]>();
        var reassembler = CreateReassembler(delivered);

        reassembler.Observe(1000, [], isSyn: true, Timestamp);

        // Segment starting at 1003 arrives before the one starting at 1001 - out of order.
        reassembler.Observe(1003, [0x03, 0x04], isSyn: false, Timestamp);
        Assert.Empty(delivered);

        reassembler.Observe(1001, [0x01, 0x02], isSyn: false, Timestamp);

        Assert.Equal([new byte[] { 0x01, 0x02 }, new byte[] { 0x03, 0x04 } ], delivered);
    }

    [Fact]
    public void DrainsAChainOfMultipleBufferedGapsAtOnce()
    {
        var delivered = new List<byte[]>();
        var reassembler = CreateReassembler(delivered);

        reassembler.Observe(1000, [], isSyn: true, Timestamp);

        reassembler.Observe(1005, [0x05], isSyn: false, Timestamp);
        reassembler.Observe(1003, [0x03, 0x04], isSyn: false, Timestamp);
        Assert.Empty(delivered);

        reassembler.Observe(1001, [0x01, 0x02], isSyn: false, Timestamp);

        Assert.Equal(
            [new byte[] { 0x01, 0x02 }, new byte[] { 0x03, 0x04 }, new byte[] { 0x05 }],
            delivered);
    }

    [Fact]
    public void IgnoresARetransmittedSegmentAlreadyDelivered()
    {
        var delivered = new List<byte[]>();
        var reassembler = CreateReassembler(delivered);

        reassembler.Observe(1000, [], isSyn: true, Timestamp);
        reassembler.Observe(1001, [0x01, 0x02], isSyn: false, Timestamp);

        // Same segment resent, as a real TCP stack would occasionally do.
        reassembler.Observe(1001, [0x01, 0x02], isSyn: false, Timestamp);

        Assert.Single(delivered);
    }

    [Fact]
    public void StartsFromTheFirstSegmentWhenTheSynWasMissed()
    {
        var delivered = new List<byte[]>();
        var reassembler = CreateReassembler(delivered);

        // Capture began mid-session: no SYN observed.
        reassembler.Observe(5000, [0xAA], isSyn: false, Timestamp);
        reassembler.Observe(5001, [0xBB], isSyn: false, Timestamp);

        Assert.Equal([new byte[] { 0xAA }, new byte[] { 0xBB }], delivered);
    }

    [Fact]
    public void HandlesSequenceNumberWraparoundCorrectly()
    {
        var delivered = new List<byte[]>();
        var reassembler = CreateReassembler(delivered);

        // Sequence number near uint.MaxValue: consumes uint.MaxValue-1 and uint.MaxValue, so the
        // next segment's data starts at 0 once the counter wraps around.
        reassembler.Observe(uint.MaxValue - 1, [0x01, 0x02], isSyn: false, Timestamp);
        reassembler.Observe(0, [0x03, 0x04], isSyn: false, Timestamp);

        Assert.Equal([new byte[] { 0x01, 0x02 }, new byte[] { 0x03, 0x04 }], delivered);
    }

    [Fact]
    public void DropsTheFurthestPendingSegmentOnceTheBufferCapIsReached()
    {
        var delivered = new List<byte[]>();
        var reassembler = CreateReassembler(delivered);

        reassembler.Observe(0, [], isSyn: true, Timestamp);

        // Fill the buffer with 64 out-of-order single-byte segments, none contiguous with the
        // next expected sequence (1), then push one more to force an eviction.
        for (var i = 0; i < 65; i++)
        {
            var sequence = (uint)(1000 + i * 10);
            reassembler.Observe(sequence, [(byte)i], isSyn: false, Timestamp);
        }

        // Now close the original gap - only the segments that survived the eviction should drain.
        reassembler.Observe(1, [0xFF], isSyn: false, Timestamp);

        Assert.NotEmpty(delivered);
        Assert.Equal(0xFF, delivered[0][0]);
    }

    private static TcpDirectionReassembler CreateReassembler(List<byte[]> delivered) =>
        new("test", (bytes, _) => delivered.Add(bytes), new LoggerConfiguration().CreateLogger());
}
