using System.Net;
using System.Net.Sockets;
using com.road.yishi.proto.player;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Network.Server;
using Game.Server.Packets;
using Game.Server.World;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.Server.Tests;

public class GamePlayerTests
{
    private const int TransportBufferSize = 4096;

    // Also guards GameClient.SendAsync against recursing into itself: that compiles fine and only
    // shows up at runtime, as a stack overflow.
    [Fact]
    public async Task SendAsyncGoesOutThroughTheSessionWithThePlayerIdAsClientId()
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
            var dataProcessor = new GameClientDataProcessor(NullLogger.Instance, TransportBufferSize);
            var gameClient = new GameClient(server, acceptedClient, TransportBufferSize, NullLogger.Instance, dataProcessor);

            var player = new GamePlayer(gameClient) { PlayerId = 287, NickName = "Xiaojian" };

            await player.SendAsync(Opcode.LoginStateMsg, new LoginStateMsg { PlayerId = 287, State = 1 });

            var receiveBuffer = new byte[512];
            var bytesRead = await connectingClient.GetStream().ReadAsync(receiveBuffer);

            var decoder = new ClientDataProcessor(NullLogger.Instance, TransportBufferSize);
            decoder.Append(receiveBuffer.AsSpan(0, bytesRead));

            Assert.Equal(FrameResult.PacketReady, decoder.TryReadPacket(out var header, out var packet));
            Assert.Equal((ushort)Opcode.LoginStateMsg, header.Code);

            // GamePlayer fills the header's clientId from its own id, so callers never pass it.
            Assert.Equal(287, header.ClientId);

            var decoded = Serializer.Deserialize<LoginStateMsg>(packet.AsSpan(PacketHeader.Size));

            Assert.Equal(287, decoded.PlayerId);
            Assert.Equal(1, decoded.State);
        }
        finally
        {
            listener.Stop();
        }
    }
}
