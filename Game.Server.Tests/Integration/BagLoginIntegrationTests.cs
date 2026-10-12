using System.Net.Sockets;
using com.road.yishi.proto.item;
using com.road.yishi.proto.player;
using Game.Database.Users.Entities;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Tests.TestSupport;
using ProtoBuf;

namespace Game.Server.Tests.Integration;

public class BagLoginIntegrationTests
{
    private const string Key = "03164f53fd73b80cfcda975c50767150";

    private static readonly byte[] Ekeys = [15, 37, 184, 242, 135, 141, 131, 131];

    [SqlServerFact]
    public async Task TheStoredItemsComeInTwoBagPacketsAfterTheInitData()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var (equipped, bagged) = await database.WithDatabaseAsync(async db =>
        {
            db.LoginSessions.Add(new LoginSession { PlayerId = playerId, KeyHash = Key, ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
            var coat = new Item { PlayerId = playerId, TemplateId = 1042002, BagType = 4, ObjectId = playerId, Pos = 2, Count = 1, Bind = true, RandomSkill1 = 70402 };
            var bow = new Item { PlayerId = playerId, TemplateId = 1012002, BagType = 1, Pos = 3, Count = 1, Bind = true, RandomSkill1 = 70202 };
            var pack = new Item { PlayerId = playerId, TemplateId = 2060202, BagType = 1, Pos = 0, Count = 1, Bind = true };
            db.Items.AddRange(coat, bow, pack);
            await db.SaveChangesAsync();

            return (coat.Id, new[] { pack.Id, bow.Id });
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
                .. TestPackets.Encrypt(new StreamCipher(Ekeys), Opcode.LoginLoadReq, new PlayerDataMsg { Castle = true, Bag = true }, playerId),
            ];

            var stream = client.GetStream();
            await stream.WriteAsync(segment);

            var packets = await TestPackets.ReadAsync(stream, Ekeys, count: 15);
            var opcodes = packets.Select(packet => (Opcode)packet.Header.Code).ToList();

            Assert.Equal([Opcode.CastleLands, Opcode.ItemMoved, Opcode.ItemMoved], opcodes[^3..]);

            var bag = Serializer.Deserialize<ItemMovedListMsg>(packets[^2].Body).Moveds;
            var equipment = Assert.Single(Serializer.Deserialize<ItemMovedListMsg>(packets[^1].Body).Moveds);

            Assert.Equal(bagged, bag.Select(moved => moved.Item.Id));
            Assert.Equal([(1, 0, 0), (1, 0, 3)], bag.Select(moved => (moved.ChangeType, moved.ChangeObjId, moved.ChangePos)));
            Assert.Equal((equipped, 1042002, 70402, playerId), (equipment.Item.Id, equipment.Item.TemplateId, equipment.Item.RandomSkill1, equipment.Item.UserId));
            Assert.Equal((4, playerId, 2), (equipment.ChangeType, equipment.ChangeObjId, equipment.ChangePos));
            Assert.Equal("2000-01-01 00:00:00", equipment.Item.BeginDate);
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }
    }
}
