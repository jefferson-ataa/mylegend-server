using System.Net.Sockets;
using com.road.yishi.proto.lucky;
using com.road.yishi.proto.player;
using Game.Database.Users.Entities;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Packets.Dispatch;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using ProtoBuf;

namespace Game.Server.Tests.Integration;

public class RefiningSoulIntegrationTests
{
    private const string Key = "03164f53fd73b80cfcda975c50767150";

    private static readonly byte[] Ekeys = [15, 37, 184, 242, 135, 141, 131, 131];

    [SqlServerFact]
    public async Task ASummoningOverTheSocketSpendsTheDiamondsAndIsSavedForTheDay()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        await database.WithDatabaseAsync(async db =>
        {
            db.LoginSessions.Add(new LoginSession { PlayerId = playerId, KeyHash = Key, ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
            await db.Players.Where(player => player.Id == playerId).ExecuteUpdateAsync(set => set.SetProperty(player => player.Grades, 24).SetProperty(player => player.Point, 100));
            await db.SaveChangesAsync();

            return 0;
        });
        long swappedSoul;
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
                .. TestPackets.Encrypt(cipher, Opcode.RefiningSoulRefresh, new EmptyMessage(), playerId),
                .. TestPackets.Encrypt(cipher, Opcode.RefiningSoulSwap, new EmptyMessage(), playerId),
            ];

            var stream = client.GetStream();
            await stream.WriteAsync(segment);

            var packets = await TestPackets.ReadAsync(stream, Ekeys, count: 5);
            var opcodes = packets.Select(packet => (Opcode)packet.Header.Code).ToList();

            Assert.Equal([Opcode.PlayerInfo, Opcode.RefiningSoulRefreshed, Opcode.RefiningSoulRefreshed, Opcode.PlayerInfo, Opcode.LeedUpdated], opcodes);

            var refreshed = Serializer.Deserialize<PlayerRefiningSoulMsg>(packets[1].Body);
            var swapped = Serializer.Deserialize<PlayerRefiningSoulMsg>(packets[2].Body);

            Assert.Equal((0, 20), (refreshed.Count, refreshed.remainCount));
            Assert.Equal((1, 19), (swapped.Count, swapped.remainCount));
            swappedSoul = swapped.Soul;
            Assert.Equal(98, Serializer.Deserialize<PlayerMsg>(packets[3].Body).Point);
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }

        var stored = await database.WithDatabaseAsync(db => db.Players.AsNoTracking().SingleAsync(player => player.Id == playerId));

        Assert.Equal((98, 1, swappedSoul), (stored.Point, stored.RefiningSoulCount, stored.Strategy));
        Assert.NotEqual(default, stored.RefiningSoulAt);
    }
}
