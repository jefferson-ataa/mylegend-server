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
    public async Task ConcurrentSendsOnTheSameConnectionArriveUncorrupted()
    {
        const int packetCount = 50;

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

            // Every task races to encrypt+write at once. Without the lock in EncryptAndWriteAsync,
            // this reliably desyncs the shared send cipher and the decode loop below fails to frame
            // some or all of the packets.
            var sends = Enumerable.Range(0, packetCount)
                .Select(i => baseClient.SendAsync((ushort)(1000 + i), BitConverter.GetBytes(i)));

            await Task.WhenAll(sends);

            var decoder = new ClientDataProcessor(NullLogger.Instance, TransportBufferSize);
            var stream = connectingClient.GetStream();
            var received = new Dictionary<ushort, int>();
            var readBuffer = new byte[4096];

            while (received.Count < packetCount)
            {
                var bytesRead = await stream.ReadAsync(readBuffer);
                Assert.True(bytesRead > 0, "Connection closed before every packet arrived");

                decoder.Append(readBuffer.AsSpan(0, bytesRead));

                while (decoder.TryReadPacket(out var header, out var packet) == FrameResult.PacketReady)
                {
                    received.Add(header.Code, BitConverter.ToInt32(packet.AsSpan(PacketHeader.Size)));
                }
            }

            Assert.Equal(packetCount, received.Count);

            for (var i = 0; i < packetCount; i++)
            {
                Assert.Equal(i, received[(ushort)(1000 + i)]);
            }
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
