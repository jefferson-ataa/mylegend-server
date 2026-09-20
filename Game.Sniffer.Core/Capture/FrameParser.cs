using System.Net;
using PacketDotNet;

namespace Game.Sniffer.Core.Capture;

public readonly record struct ParsedSegment(
    IPEndPoint Source,
    IPEndPoint Destination,
    uint SequenceNumber,
    bool Syn,
    bool Fin,
    bool Reset,
    byte[] Payload);

// Pulls the TCP segment out of a raw captured frame. Shared between live capture
// (NetworkCapture) and offline .pcap replay (PcapFileReplayer) - both read frames the same shape
// (link type + bytes), whether they come from a live device or a file on disk.
public static class FrameParser
{
    public static ParsedSegment? TryParse(LinkLayers linkType, byte[] data)
    {
        var packet = Packet.ParsePacket(linkType, data);
        var tcpPacket = packet.Extract<TcpPacket>();

        if (tcpPacket?.ParentPacket is not IPPacket ipPacket)
        {
            return null;
        }

        return new ParsedSegment(
            new IPEndPoint(ipPacket.SourceAddress, tcpPacket.SourcePort),
            new IPEndPoint(ipPacket.DestinationAddress, tcpPacket.DestinationPort),
            tcpPacket.SequenceNumber,
            tcpPacket.Synchronize,
            tcpPacket.Finished,
            tcpPacket.Reset,
            tcpPacket.PayloadData);
    }
}
