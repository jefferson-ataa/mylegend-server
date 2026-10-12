using System.Net.Sockets;
using com.road.yishi.proto.army;
using com.road.yishi.proto.item;
using com.road.yishi.proto.player;
using Game.Database.Users.Entities;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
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

    [SqlServerFact]
    public async Task EquippingTheBowOverTheSocketSendsTheHeroWithTheWeaponAndBothCells()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var bowId = await database.WithDatabaseAsync(async db =>
        {
            db.LoginSessions.Add(new LoginSession { PlayerId = playerId, KeyHash = Key, ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
            var bow = new Item { PlayerId = playerId, TemplateId = 1012002, BagType = 1, Pos = 3, Count = 1, Bind = true, RandomSkill1 = 70202 };
            db.Items.Add(bow);
            await db.SaveChangesAsync();

            return bow.Id;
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
                .. TestPackets.Encrypt(cipher, Opcode.LoginLoadReq, new PlayerDataMsg { Castle = true, Bag = true }, playerId),
                .. TestPackets.Encrypt(
                    cipher,
                    Opcode.ItemMove,
                    new ItemReqMsg { BeginBagType = 1, BeginObjId = 0, BeginPos = 3, EndBagType = 4, EndObjId = playerId, EndPos = 0, Count = 1 },
                    playerId),
            ];

            var stream = client.GetStream();
            await stream.WriteAsync(segment);

            var packets = await TestPackets.ReadAsync(stream, Ekeys, count: 18);
            var opcodes = packets.Select(packet => (Opcode)packet.Header.Code).ToList();

            Assert.Equal([Opcode.ItemMoved, Opcode.PlayerInfo, Opcode.ArmySerial, Opcode.ItemMoved, Opcode.ItemMoved], opcodes[^5..]);
            Assert.Equal("/hunter_arms002", Serializer.Deserialize<ArmyMsg>(packets[^3].Body).Arm);
            Assert.Null(Assert.Single(Serializer.Deserialize<ItemMovedListMsg>(packets[^2].Body).Moveds).Item);

            var equipped = Assert.Single(Serializer.Deserialize<ItemMovedListMsg>(packets[^1].Body).Moveds);

            Assert.Equal((4, playerId, 0, bowId), (equipped.ChangeType, equipped.ChangeObjId, equipped.ChangePos, equipped.Item.Id));
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }

        var stored = await database.WithDatabaseAsync(db => db.Items.SingleAsync(item => item.Id == bowId));

        Assert.Equal((4, playerId, 0), (stored.BagType, stored.ObjectId, stored.Pos));
    }
}
