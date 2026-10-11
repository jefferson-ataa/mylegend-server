using System.Net;
using System.Net.Sockets;
using com.road.yishi.proto.building;
using com.road.yishi.proto.player;
using Game.Network.Processing;
using Game.Network.Protocol;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.Server.Tests;

public class FakeLoginFlowTests
{
    private static readonly byte[] Ekeys = [15, 37, 184, 242, 135, 141, 131, 131];

    [Fact]
    public async Task FakeLoginCompletesWithTheKeySwapInsideASingleSegment()
    {
        await using var services = TestServices.Create();
        var registry = TestServices.CreateRegistry(services, fakeModeEnabled: true);
        var settings = new ServerSettings(IPAddress.Loopback, 0, transportBufferSize: 4096, maxConnectedClients: 4, flashPolicyPort: null);
        var server = new GameServer(NullLogger<GameServer>.Instance, NullLoggerFactory.Instance, settings, registry, TestServices.CreateWorld(services));

        await server.StartAsync(CancellationToken.None);

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(server.LocalEndPoint);

            var login = TestPackets.Encrypt(
                new StreamCipher(),
                Opcode.LoginGateway,
                new LoginReqMsg { Key = "03164f53fd73b80cfcda975c50767150", Ekeys = Array.ConvertAll(Ekeys, value => (int)value) },
                clientId: 1001);
            var loginDataRequest = TestPackets.Encrypt(new StreamCipher(Ekeys), Opcode.LoginLoadReq, new PlayerDataMsg { User = true }, clientId: 1001);

            var stream = client.GetStream();
            byte[] segment = [.. login, .. loginDataRequest];
            await stream.WriteAsync(segment);

            var packets = await ReadPacketsAsync(stream, count: 12);

            Assert.Equal(
                [
                    Opcode.PlayerInfo,
                    Opcode.SendSysProperty,
                    Opcode.SendVersion,
                    Opcode.PlayerAasRefresh,
                    Opcode.ChallengeTime,
                    Opcode.SnsReq,
                    Opcode.LoadCastle,
                    Opcode.LoadBuild,
                    Opcode.LoadBuildOrder,
                    Opcode.LoadFriendList,
                    Opcode.LoadWater,
                    Opcode.PlayerLoginState,
                ],
                packets.Select(packet => (Opcode)packet.Header.Code));

            var playerMsg = Serializer.Deserialize<PlayerMsg>(packets[0].Body);

            Assert.Equal(1001, playerMsg.PlayerId);
            Assert.NotNull(playerMsg.QuestSite);

            var buildings = Serializer.Deserialize<BuildingInfoListMsg>(packets[7].Body);

            Assert.Equal([40201, 120101, 90103], buildings.Buildings.Select(building => building.TemplateId));
            Assert.Equal([402, 1201, 901], buildings.Buildings.Select(building => building.SonType));

            var buildOrder = Assert.Single(Serializer.Deserialize<BuildOrderList>(packets[8].Body).BuildOrders);

            Assert.Equal(1, buildOrder.OrderId);
            Assert.Equal(0, buildOrder.NeedTime);
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }
    }

    private static async Task<List<(PacketHeader Header, byte[] Body)>> ReadPacketsAsync(NetworkStream stream, int count)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var decoder = new ClientDataProcessor(NullLogger.Instance, 4096);
        var buffer = new byte[4096];
        var packets = new List<(PacketHeader, byte[])>();

        decoder.SetReceiveKey(Ekeys);

        while (packets.Count < count)
        {
            var bytesRead = await stream.ReadAsync(buffer, timeout.Token);
            Assert.True(bytesRead > 0, $"Connection closed after {packets.Count} of {count} packets");

            decoder.Append(buffer.AsSpan(0, bytesRead));

            while (decoder.TryReadPacket(out var header, out var packet) == FrameResult.PacketReady)
            {
                packets.Add((header, packet[PacketHeader.Size..]));
            }
        }

        return packets;
    }
}
