using com.road.yishi.proto.fashion;
using com.road.yishi.proto.leed;
using Game.Database.Users.Entities;
using Game.Server.Enums;
using Game.TestClient;

namespace Game.Server.Tests.Integration;

public class HeadlessClientIntegrationTests
{
    private const string Key = "03164f53fd73b80cfcda975c50767150";

    [SqlServerFact]
    public async Task TheHeadlessClientLogsInSendsJsonBodiesAndDecodesTheAnswers()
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
            using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await using var client = new HeadlessClient();
            var quiet = TimeSpan.FromMilliseconds(500);

            await client.ConnectAsync(server.LocalEndPoint, cancel.Token);
            await client.LoginAsync(playerId, Key, cancel.Token);
            var login = await client.ReceiveAsync(quiet, cancel.Token);

            await client.SendJsonAsync((ushort)Opcode.LoginLoadReq, """{"Castle":true,"Leed":true}""", cancel.Token);
            var loaded = await client.ReceiveAsync(quiet, cancel.Token);

            await client.SendJsonAsync((ushort)Opcode.FashionInfo, "", cancel.Token);
            var fashion = Assert.Single(await client.ReceiveAsync(quiet, cancel.Token));

            Assert.Equal(("U_C_PLAYER_INFO", "Heroi"), (Assert.Single(login).Name, ((com.road.yishi.proto.player.PlayerMsg)login[0].Message!).NickName));
            Assert.Equal(5, Assert.IsType<LeedUpdatedRspMsg>(loaded.Single(packet => packet.Code == (ushort)Opcode.LeedUpdated).Message).totalNum);
            Assert.Equal([1090101, 1120101], Assert.IsType<FashionMsg>(fashion.Message).FashionIds);
            Assert.Contains("1090101", fashion.Json);
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }
    }
}
