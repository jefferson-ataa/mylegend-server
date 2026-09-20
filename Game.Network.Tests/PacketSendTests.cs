using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Network.Server;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Network.Tests;

public class PacketSendTests
{
    private const int TransportBufferSize = 4096;

    [Fact]
    public async Task SendAsyncProducesAPacketTheReceivePathCanDecode()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        try
        {
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;

            using var connectingClient = new TcpClient();
            var connectTask = connectingClient.ConnectAsync(IPAddress.Loopback, port);
            using var acceptedClient = await listener.AcceptTcpClientAsync();
            await connectTask;

            var server = new BaseServer(IPAddress.Loopback, 0, maxConnectedClients: 1, TransportBufferSize, NullLoggerFactory.Instance);
            var dataProcessor = new ClientDataProcessor(NullLogger.Instance, TransportBufferSize);
            var baseClient = new BaseClient(server, acceptedClient, TransportBufferSize, NullLogger.Instance, dataProcessor);
            var body = new byte[] { 0xAA, 0xBB, 0xCC };

            await baseClient.SendAsync(1234, body, clientId: 42, extend1: 7, extend2: 9);

            var receiveBuffer = new byte[256];
            var bytesRead = await connectingClient.GetStream().ReadAsync(receiveBuffer);

            var decoder = new ClientDataProcessor(NullLogger.Instance, TransportBufferSize);
            decoder.Append(receiveBuffer.AsSpan(0, bytesRead));

            var result = decoder.TryReadPacket(out var header, out var packet);

            Assert.Equal(FrameResult.PacketReady, result);
            Assert.Equal((ushort)1234, header.Code);
            Assert.Equal(42, header.ClientId);
            Assert.Equal(7, header.Extend1);
            Assert.Equal(9, header.Extend2);
            Assert.Equal(body, packet[PacketHeader.Size..]);
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public void WriteProducesTheExpectedHeaderLayoutAndCopiesTheBody()
    {
        var body = new byte[] { 0x01, 0x02 };
        var destination = new byte[PacketHeader.Size + body.Length];

        PacketHeader.Write(destination, code: 99, clientId: 1001, body, extend1: 5, extend2: 6);

        Assert.Equal(PacketHeader.ExpectedMagic, BinaryPrimitives.ReadUInt16BigEndian(destination));
        Assert.Equal((ushort)destination.Length, BinaryPrimitives.ReadUInt16BigEndian(destination.AsSpan(2)));
        Assert.Equal((ushort)99, BinaryPrimitives.ReadUInt16BigEndian(destination.AsSpan(6)));
        Assert.Equal(1001, BinaryPrimitives.ReadInt32BigEndian(destination.AsSpan(8)));
        Assert.Equal(5, BinaryPrimitives.ReadInt32BigEndian(destination.AsSpan(12)));
        Assert.Equal(6, BinaryPrimitives.ReadInt32BigEndian(destination.AsSpan(16)));
        Assert.Equal(body, destination[PacketHeader.Size..]);
    }

    [Fact]
    public async Task SendAsyncThrowsWhenTheBodyIsTooLargeToFrame()
    {
        var server = new BaseServer(IPAddress.Loopback, 0, maxConnectedClients: 1, TransportBufferSize, NullLoggerFactory.Instance);
        var dataProcessor = new ClientDataProcessor(NullLogger.Instance, TransportBufferSize);
        using var client = new TcpClient();
        var baseClient = new BaseClient(server, client, TransportBufferSize, NullLogger.Instance, dataProcessor);
        var oversizedBody = new byte[ushort.MaxValue];

        await Assert.ThrowsAsync<ArgumentException>(() => baseClient.SendAsync(1, oversizedBody));
    }
}
