using System.Buffers.Binary;
using System.Net;
using System.Net.NetworkInformation;
using com.road.yishi.proto.player;
using Game.Network.Protocol;
using Game.Sniffer.Core.Capture;
using PacketDotNet;
using ProtoBuf;
using Serilog;
using SharpPcap;
using SharpPcap.LibPcap;

namespace Game.Sniffer.Core.Tests;

// Validates the whole file round-trip - write a .pcap with CaptureFileWriterDevice (the same code
// path NetworkCapture uses live), read it back with PcapFileReplayer - without touching Npcap or
// a real NIC. A handshake plus a post-rekey packet proves the offline pipeline rekeys and decodes
// exactly like the live one already tested in TcpSessionTests.
public class PcapFileReplayerTests
{
    private static readonly PhysicalAddress SourceMac = PhysicalAddress.Parse("00-11-22-33-44-55");
    private static readonly PhysicalAddress DestinationMac = PhysicalAddress.Parse("66-77-88-99-AA-BB");
    private static readonly IPEndPoint Server = new(IPAddress.Parse("10.0.0.2"), 5004);
    private static readonly IPEndPoint Client = new(IPAddress.Parse("10.0.0.1"), 51000);

    [Fact]
    public void ReplaysAWrittenPcapFileAndRekeysCorrectly()
    {
        var path = Path.Combine(Path.GetTempPath(), $"game-sniffer-test-{Guid.NewGuid():N}.pcap");

        try
        {
            var newKey = new byte[] { 11, 22, 33, 44, 55, 66, 77, 88 };
            var loginRequest = BuildLoginReqPacket(newKey);

            var defaultCipher = new StreamCipher();
            var encryptedLoginRequest = new byte[loginRequest.Length];
            defaultCipher.Encrypt(loginRequest, encryptedLoginRequest);

            var second = BuildPacket(1001, [0xAA, 0xBB]);
            var newKeyCipher = new StreamCipher();
            newKeyCipher.SetKey(newKey);
            var encryptedSecond = new byte[second.Length];
            newKeyCipher.Encrypt(second, encryptedSecond);

            const uint baseSequence = 1000;

            WritePcapFile(
                path,
                BuildFrame(Client, Server, baseSequence, syn: true, []),
                BuildFrame(Client, Server, baseSequence + 1, syn: false, encryptedLoginRequest),
                BuildFrame(Client, Server, baseSequence + 1 + (uint)encryptedLoginRequest.Length, syn: false, encryptedSecond));

            var logger = new LoggerConfiguration().CreateLogger();
            var observed = PcapFileReplayer.Replay(path, Server, logger);

            Assert.Equal(2, observed.Count);
            Assert.Equal((ushort)20001, observed[0].Code);
            Assert.Equal("LoginReqMsg", observed[0].OpcodeName);
            Assert.Equal(PacketDirection.ClientToServer, observed[0].Direction);

            Assert.Equal((ushort)1001, observed[1].Code);
            Assert.True(observed[1].ChecksumOk);
            Assert.Equal(new byte[] { 0xAA, 0xBB }, observed[1].Body);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void WritePcapFile(string path, params byte[][] frames)
    {
        var writer = new CaptureFileWriterDevice(path, FileMode.Create);

        writer.Open(new DeviceConfiguration { LinkLayerType = LinkLayers.Ethernet });

        foreach (var frame in frames)
        {
            writer.Write(new RawCapture(LinkLayers.Ethernet, new PosixTimeval(DateTime.UtcNow), frame));
        }

        writer.Close();
    }

    private static byte[] BuildFrame(IPEndPoint source, IPEndPoint destination, uint sequenceNumber, bool syn, byte[] payload)
    {
        var tcp = new TcpPacket((ushort)source.Port, (ushort)destination.Port)
        {
            SequenceNumber = sequenceNumber,
            Synchronize = syn,
            PayloadData = payload,
        };

        var ip = new IPv4Packet(source.Address, destination.Address)
        {
            Protocol = ProtocolType.Tcp,
            PayloadPacket = tcp,
        };

        var ethernet = new EthernetPacket(SourceMac, DestinationMac, EthernetType.IPv4) { PayloadPacket = ip };

        return ethernet.Bytes;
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
}
