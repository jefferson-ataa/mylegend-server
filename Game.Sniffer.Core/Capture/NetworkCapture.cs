using System.Net;
using PacketDotNet;
using Serilog;
using SharpPcap;
using SharpPcap.LibPcap;

namespace Game.Sniffer.Core.Capture;

// Live capture off a real (or Npcap loopback) adapter. Optionally also saves every raw frame to a
// standard .pcap file via CaptureFileWriterDevice, independent of whether the frame could be
// decoded - the save path is a straight copy of what came off the wire, decoding is a separate,
// best-effort concern for the console/UI.
public sealed class NetworkCapture(ICaptureDevice device, IPEndPoint server, ILogger logger, string? saveToPath = null)
{
    private readonly TcpSessionTable _sessions = new(server, logger);

    private CaptureFileWriterDevice? _writer;

    public event Action<ObservedPacket>? PacketObserved
    {
        add => _sessions.PacketObserved += value;
        remove => _sessions.PacketObserved -= value;
    }

    public void Start()
    {
        device.Open(DeviceModes.Promiscuous, 1000);

        try
        {
            device.Filter = $"host {server.Address} and tcp port {server.Port}";
        }
        catch (PcapException ex)
        {
            // Not every device (notably some loopback adapters) supports a BPF filter -
            // fall back to capturing everything and filtering in OnPacketArrival instead.
            logger.Warning(ex, "Device does not support a capture filter; filtering in software instead");
        }

        device.OnPacketArrival += OnPacketArrival;
        device.StartCapture();

        logger.Information("Capturing on {Device}, watching {Server}", device.Description, server);
    }

    public void Stop()
    {
        device.OnPacketArrival -= OnPacketArrival;
        device.StopCapture();
        device.Close();
        _writer?.Close();
    }

    private void OnPacketArrival(object sender, PacketCapture e)
    {
        var raw = e.GetPacket();

        if (saveToPath is not null)
        {
            // Deferred to the first frame: the writer needs the capture's link-layer type to
            // write a valid .pcap header, and there is no cheap way to know it before that.
            _writer ??= OpenWriter(raw.LinkLayerType);
            _writer.Write(raw);
        }

        try
        {
            var segment = FrameParser.TryParse(raw.LinkLayerType, raw.Data);

            if (segment is not { } parsed)
            {
                return;
            }

            if (!parsed.Source.Equals(server) && !parsed.Destination.Equals(server))
            {
                // Software-side filter, only needed when the device rejected the BPF filter above.
                return;
            }

            var timestamp = new DateTimeOffset(raw.Timeval.Date, TimeSpan.Zero);

            _sessions.Observe(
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
            // A malformed or unexpected frame must never take the capture loop down.
            logger.Warning(ex, "Failed to process a captured frame");
        }
    }

    private CaptureFileWriterDevice OpenWriter(LinkLayers linkType)
    {
        var directory = Path.GetDirectoryName(saveToPath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var writer = new CaptureFileWriterDevice(saveToPath!, FileMode.Create);

        writer.Open(new DeviceConfiguration { LinkLayerType = linkType });

        logger.Information("Saving raw capture to {Path}", saveToPath);

        return writer;
    }
}
