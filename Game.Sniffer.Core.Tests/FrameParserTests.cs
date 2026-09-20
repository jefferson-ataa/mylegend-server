using System.Net;
using System.Net.NetworkInformation;
using Game.Sniffer.Core.Capture;
using PacketDotNet;

namespace Game.Sniffer.Core.Tests;

public class FrameParserTests
{
    private static readonly PhysicalAddress SourceMac = PhysicalAddress.Parse("00-11-22-33-44-55");
    private static readonly PhysicalAddress DestinationMac = PhysicalAddress.Parse("66-77-88-99-AA-BB");

    [Fact]
    public void ExtractsEndpointsSequenceNumberFlagsAndPayloadFromAnEthernetFrame()
    {
        var payload = new byte[] { 0xDE, 0xAD, 0xBE, 0xEF };
        var frame = BuildFrame(
            IPAddress.Parse("10.0.0.1"), 51000,
            IPAddress.Parse("10.0.0.2"), 5004,
            sequenceNumber: 123456,
            syn: false, fin: false, reset: false,
            payload);

        var segment = FrameParser.TryParse(LinkLayers.Ethernet, frame);

        Assert.NotNull(segment);
        Assert.Equal(new IPEndPoint(IPAddress.Parse("10.0.0.1"), 51000), segment.Value.Source);
        Assert.Equal(new IPEndPoint(IPAddress.Parse("10.0.0.2"), 5004), segment.Value.Destination);
        Assert.Equal(123456u, segment.Value.SequenceNumber);
        Assert.False(segment.Value.Syn);
        Assert.False(segment.Value.Fin);
        Assert.False(segment.Value.Reset);
        Assert.Equal(payload, segment.Value.Payload);
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void ExtractsTcpFlagsCorrectly(bool syn, bool fin, bool reset)
    {
        var frame = BuildFrame(
            IPAddress.Parse("10.0.0.1"), 51000,
            IPAddress.Parse("10.0.0.2"), 5004,
            sequenceNumber: 1,
            syn, fin, reset,
            []);

        var segment = FrameParser.TryParse(LinkLayers.Ethernet, frame);

        Assert.NotNull(segment);
        Assert.Equal(syn, segment.Value.Syn);
        Assert.Equal(fin, segment.Value.Fin);
        Assert.Equal(reset, segment.Value.Reset);
    }

    [Fact]
    public void ReturnsNullForANonTcpFrame()
    {
        var udp = new UdpPacket(1234, 5678) { PayloadData = [0x01] };
        var ip = new IPv4Packet(IPAddress.Parse("10.0.0.1"), IPAddress.Parse("10.0.0.2"))
        {
            Protocol = ProtocolType.Udp,
            PayloadPacket = udp,
        };
        var ethernet = new EthernetPacket(SourceMac, DestinationMac, EthernetType.IPv4) { PayloadPacket = ip };

        var segment = FrameParser.TryParse(LinkLayers.Ethernet, ethernet.Bytes);

        Assert.Null(segment);
    }

    private static byte[] BuildFrame(
        IPAddress sourceIp, ushort sourcePort,
        IPAddress destinationIp, ushort destinationPort,
        uint sequenceNumber,
        bool syn, bool fin, bool reset,
        byte[] payload)
    {
        var tcp = new TcpPacket(sourcePort, destinationPort)
        {
            SequenceNumber = sequenceNumber,
            Synchronize = syn,
            Finished = fin,
            Reset = reset,
            PayloadData = payload,
        };

        var ip = new IPv4Packet(sourceIp, destinationIp)
        {
            Protocol = ProtocolType.Tcp,
            PayloadPacket = tcp,
        };

        var ethernet = new EthernetPacket(SourceMac, DestinationMac, EthernetType.IPv4) { PayloadPacket = ip };

        return ethernet.Bytes;
    }
}
