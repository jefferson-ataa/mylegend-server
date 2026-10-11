using Game.Server.Network;
using System.Net;
using System.Net.Sockets;
using com.road.yishi.proto.player;
using Game.Network.Clients;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Network.Server;
using Game.Server.Packets;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.Server.Tests;

public class BaseClientSendExtensionsTests
{
    private const int TransportBufferSize = 4096;

    [Fact]
    public async Task SendAsyncSerializesAndFramesAProtoMessage()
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
            var dataProcessor = new GameClientDataProcessor(NullLogger.Instance, TransportBufferSize, TestServices.CreateRegistry());
            var baseClient = new BaseClient(server, acceptedClient, TransportBufferSize, NullLogger.Instance, dataProcessor);

            var message = new LoginReqMsg
            {
                PlayerId = 1001,
                Key = "03164f53fd73b80cfcda975c50767150",
                Ekeys = [15, 37, 184, 242, 135, 141, 131, 131],
            };

            await baseClient.SendAsync(Opcode.LoginGateway, message, clientId: 1001);

            var receiveBuffer = new byte[512];
            var bytesRead = await connectingClient.GetStream().ReadAsync(receiveBuffer);

            var decoder = new ClientDataProcessor(NullLogger.Instance, TransportBufferSize);
            decoder.Append(receiveBuffer.AsSpan(0, bytesRead));

            var result = decoder.TryReadPacket(out var header, out var packet);

            Assert.Equal(FrameResult.PacketReady, result);
            Assert.Equal((ushort)Opcode.LoginGateway, header.Code);
            Assert.Equal(1001, header.ClientId);

            var decoded = Serializer.Deserialize<LoginReqMsg>(packet.AsSpan(PacketHeader.Size));

            Assert.Equal(message.PlayerId, decoded.PlayerId);
            Assert.Equal(message.Key, decoded.Key);
            Assert.Equal(message.Ekeys, decoded.Ekeys);
        }
        finally
        {
            listener.Stop();
        }
    }
}
