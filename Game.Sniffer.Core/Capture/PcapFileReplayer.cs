using System.Net;
using Serilog;
using SharpPcap;
using SharpPcap.LibPcap;

namespace Game.Sniffer.Core.Capture;

// Offline counterpart to NetworkCapture: reads a previously saved .pcap file frame by frame and
// runs it through the exact same TcpSessionTable/TcpSession/PacketStreamDecoder pipeline used for
// live capture - a synchronous loop rather than NetworkCapture's event-driven model, because a
// file has a definite end and the caller (the WinForms viewer) needs a reliable "done loading"
// moment, not an open-ended stream of events.
public static class PcapFileReplayer
{
    public static IReadOnlyList<ObservedPacket> Replay(
        string path,
        IPEndPoint server,
        ILogger logger,
        IProgress<int>? progress = null)
    {
        var observed = new List<ObservedPacket>();
        var sessions = new TcpSessionTable(server, logger);

        sessions.PacketObserved += observed.Add;

        using var reader = new CaptureFileReaderDevice(path);
        reader.Open(new DeviceConfiguration());

        var frameCount = 0;

        while (reader.GetNextPacket(out var capture) == GetPacketStatus.PacketRead)
        {
            frameCount++;

            try
            {
                var raw = capture.GetPacket();
                var segment = FrameParser.TryParse(raw.LinkLayerType, raw.Data);

                if (segment is not { } parsed)
                {
                    continue;
                }

                if (!parsed.Source.Equals(server) && !parsed.Destination.Equals(server))
                {
                    continue;
                }

                var timestamp = new DateTimeOffset(raw.Timeval.Date, TimeSpan.Zero);

                sessions.Observe(
                    parsed.Source,
                    parsed.Destination,
                    parsed.SequenceNumber,
                    parsed.Payload,
                    parsed.Syn,
                    parsed.Fin,
                    parsed.Reset,
                    timestamp);
            }
            catch (Exception ex)
            {
                logger.Warning(ex, "Failed to process frame {FrameCount} while replaying {Path}", frameCount, path);
            }

            if (frameCount % 256 == 0)
            {
                progress?.Report(frameCount);
            }
        }

        progress?.Report(frameCount);

        return observed;
    }
}
