using System.Net.Sockets;
using com.road.yishi.proto.campaign;
using com.road.yishi.proto.player;
using Game.Database.Users.Entities;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Tests.Integration;

public class CampaignEnterIntegrationTests
{
    private const string Key = "03164f53fd73b80cfcda975c50767150";

    private static readonly byte[] Ekeys = [15, 37, 184, 242, 135, 141, 131, 131];

    [SqlServerFact]
    public async Task ANewPlayerEntersTheWolfDenOverTheSocketAndKeepsTheSpentEnergy()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        await database.WithDatabaseAsync(async db =>
        {
            db.LoginSessions.Add(new LoginSession { PlayerId = playerId, KeyHash = Key, ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
            return await db.SaveChangesAsync();
        });
        var server = database.Server;

        await server.StartAsync(CancellationToken.None);

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(server.LocalEndPoint);

            var cipher = new StreamCipher(Ekeys);
            byte[] segment =
            [
                .. TestPackets.Encrypt(
                    new StreamCipher(),
                    Opcode.LoginGateway,
                    new LoginReqMsg { Key = Key, Ekeys = Array.ConvertAll(Ekeys, value => (int)value) },
                    playerId),
                .. TestPackets.Encrypt(cipher, Opcode.LoginLoadReq, new PlayerDataMsg { Castle = true }, playerId),
                .. TestPackets.Encrypt(cipher, Opcode.CampaignEnter, new CampaignReqMsg { ParaInt1 = 1, ParaInt2 = 1001 }, playerId),
            ];

            var stream = client.GetStream();
            await stream.WriteAsync(segment);

            var packets = await TestPackets.ReadAsync(stream, Ekeys, count: 22);
            var opcodes = packets.Select(packet => (Opcode)packet.Header.Code).ToList();

            Assert.Equal(
                [Opcode.RoomCreated, Opcode.MapUpdated, Opcode.RoomEnter, Opcode.CampaignNodeList, Opcode.CampaignFog, Opcode.PlayerMovie, Opcode.Plot, Opcode.PlayerInfo, Opcode.ChatChannel],
                opcodes[^9..]);
            Assert.Equal(200, ProtoBuf.Serializer.Deserialize<PlayerMsg>(packets[0].Body).Weary);
            Assert.Equal(180, ProtoBuf.Serializer.Deserialize<PlayerMsg>(packets[^2].Body).Weary);
            Assert.Equal(1011, ProtoBuf.Serializer.Deserialize<CampaignFogMsg>(packets[^5].Body).maptempId);
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }

        Assert.Equal(180, await database.WithDatabaseAsync(db => db.Players.Where(player => player.Id == playerId).Select(player => player.Weary).SingleAsync()));
    }
}
