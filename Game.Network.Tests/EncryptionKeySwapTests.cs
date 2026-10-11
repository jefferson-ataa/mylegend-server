using System.Net;
using System.Net.Sockets;
using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Network.Server;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Network.Tests;

public class EncryptionKeySwapTests
{
    private const int TransportBufferSize = 4096;

    private static readonly byte[] NewKey = [1, 2, 3, 4, 5, 6, 7, 8];

    [Fact]
    public async Task SendAsyncUsesTheKeySetBySetEncryptionKeys()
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

            baseClient.SetEncryptionKeys(NewKey);

            var body = new byte[] { 0xDE, 0xAD };
            await baseClient.SendAsync(42, body);

            var receiveBuffer = new byte[256];
            var bytesRead = await connectingClient.GetStream().ReadAsync(receiveBuffer);

            var wrongKeyDecoder = new ClientDataProcessor(NullLogger.Instance, TransportBufferSize);
            wrongKeyDecoder.Append(receiveBuffer.AsSpan(0, bytesRead));

            Assert.Equal(FrameResult.NeedMoreData, wrongKeyDecoder.TryReadPacket(out _, out _));

            var rightKeyDecoder = new ClientDataProcessor(NullLogger.Instance, TransportBufferSize);
            rightKeyDecoder.SetReceiveKey(NewKey);
            rightKeyDecoder.Append(receiveBuffer.AsSpan(0, bytesRead));

            var result = rightKeyDecoder.TryReadPacket(out var header, out var packet);

            Assert.Equal(FrameResult.PacketReady, result);
            Assert.Equal((ushort)42, header.Code);
            Assert.Equal(body, packet[PacketHeader.Size..]);
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public void SetReceiveKeyChangesWhichKeyDecodesIncomingBytes()
    {
        var sender = new StreamCipher();
        sender.SetKey(NewKey);

        var plain = new byte[] { 0x71, 0xAB, 0x00, 0x16, 0x00, 0x00, 0x00, 0x07, 0x00, 0x00, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x99, 0x88 };
        var checksum = PacketHeader.ComputeChecksum(plain);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(plain.AsSpan(4), checksum);

        var cipher = new byte[plain.Length];
        sender.Encrypt(plain, cipher);

        var decoder = new ClientDataProcessor(NullLogger.Instance, TransportBufferSize);
        decoder.SetReceiveKey(NewKey);
        decoder.Append(cipher);

        var result = decoder.TryReadPacket(out var header, out var packet);

        Assert.Equal(FrameResult.PacketReady, result);
        Assert.Equal((ushort)7, header.Code);
        Assert.Equal(new byte[] { 0x99, 0x88 }, packet[PacketHeader.Size..]);
    }

    [Fact]
    public async Task KeySwapAppliesAtItsPositionInTheSendQueue()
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

            var before = baseClient.SendAsync(1, [0x01]);
            baseClient.SetEncryptionKeys(NewKey);
            var after = baseClient.SendAsync(2, [0x02]);

            await Task.WhenAll(before, after);

            var decoder = new ClientDataProcessor(NullLogger.Instance, TransportBufferSize);
            var stream = connectingClient.GetStream();
            var buffer = new byte[256];
            var codes = new List<ushort>();

            while (codes.Count < 2)
            {
                var bytesRead = await stream.ReadAsync(buffer);
                Assert.True(bytesRead > 0, "Connection closed before both packets arrived");

                decoder.Append(buffer.AsSpan(0, bytesRead));

                while (decoder.TryReadPacket(out var header, out _) == FrameResult.PacketReady)
                {
                    codes.Add(header.Code);

                    decoder.SetReceiveKey(NewKey);
                }
            }

            Assert.Equal([(ushort)1, (ushort)2], codes);
        }
        finally
        {
            listener.Stop();
        }
    }
}
