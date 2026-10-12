using System.Net.Sockets;
using com.road.yishi.proto.leed;
using com.road.yishi.proto.player;
using Game.Database.Users.Entities;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using ProtoBuf;

namespace Game.Server.Tests.Integration;

public class DailyGuideIntegrationTests
{
    private const string Key = "03164f53fd73b80cfcda975c50767150";

    private static readonly byte[] Ekeys = [15, 37, 184, 242, 135, 141, 131, 131];

    [SqlServerFact]
    public async Task TheLoginTicksTheDailyLoginSendsTheGuideAndSavesIt()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        await database.WithDatabaseAsync(async db =>
        {
            db.LoginSessions.Add(new LoginSession { PlayerId = playerId, KeyHash = Key, ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
            await db.SaveChangesAsync();

            return 0;
        });
        var server = database.Server;

        await server.StartAsync(CancellationToken.None);

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(server.LocalEndPoint);

            byte[] segment =
            [
                .. TestPackets.Encrypt(
                    new StreamCipher(),
                    Opcode.LoginGateway,
                    new LoginReqMsg { Key = Key, Ekeys = Array.ConvertAll(Ekeys, value => (int)value) },
                    playerId),
                .. TestPackets.Encrypt(new StreamCipher(Ekeys), Opcode.LoginLoadReq, new PlayerDataMsg { Castle = true, Leed = true }, playerId),
            ];

            var stream = client.GetStream();
            await stream.WriteAsync(segment);

            var packets = await TestPackets.ReadAsync(stream, Ekeys, count: 14);

            Assert.Equal(Opcode.LeedUpdated, (Opcode)packets[^1].Header.Code);

            var guide = Serializer.Deserialize<LeedUpdatedRspMsg>(packets[^1].Body);

            Assert.Equal(21, guide.Leeds.Count);
            Assert.Equal(5, guide.totalNum);
            Assert.Equal((1, 1, true), (guide.Leeds[^1].TemplateId, guide.Leeds[^1].CurrentCount, guide.Leeds[^1].IsComplete));
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }

        var stored = await database.WithDatabaseAsync(db => db.Leeds.AsNoTracking().SingleAsync(leed => leed.PlayerId == playerId));

        Assert.Equal((1, 1, true), (stored.TemplateId, stored.CurrentCount, stored.IsComplete));
    }
}
