using System.Net.Sockets;
using com.road.yishi.proto.building;
using com.road.yishi.proto.army;
using com.road.yishi.proto.campaign;
using com.road.yishi.proto.novice;
using com.road.yishi.proto.player;
using com.road.yishi.proto.room;
using Game.Database.Users.Entities;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using ProtoBuf;

namespace Game.Server.Tests.Integration;

public class NewAccountLoginIntegrationTests
{
    private const string Key = "03164f53fd73b80cfcda975c50767150";

    private static readonly byte[] Ekeys = [15, 37, 184, 242, 135, 141, 131, 131];

    [SqlServerFact]
    public async Task APlayerRegisteredOverHttpGetsACastleLogsInAndEntersTheTrainingCampaign()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await AddRegisteredWithoutCastleAsync(database);
        var server = database.Server;

        await server.StartAsync(CancellationToken.None);

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(server.LocalEndPoint);

            var loadCipher = new StreamCipher(Ekeys);
            byte[] segment =
            [
                .. TestPackets.Encrypt(
                    new StreamCipher(),
                    Opcode.LoginGateway,
                    new LoginReqMsg { Key = Key, Ekeys = Array.ConvertAll(Ekeys, value => (int)value) },
                    playerId),
                .. TestPackets.Encrypt(loadCipher, Opcode.LoginLoadReq, new PlayerDataMsg { Castle = true }, playerId),
                .. TestPackets.Encrypt(loadCipher, Opcode.LoginLoadReq, new PlayerDataMsg { Quest = true }, playerId),
                .. TestPackets.Encrypt(loadCipher, Opcode.CampaignTraining, new NoviceReqMsgMsg { Type = 1 }, playerId),
            ];

            var stream = client.GetStream();
            await stream.WriteAsync(segment);

            var packets = await TestPackets.ReadAsync(stream, Ekeys, count: 22);
            var opcodes = packets.Select(packet => (Opcode)packet.Header.Code).ToList();

            Assert.Equal(Opcode.PlayerInfo, opcodes[0]);
            Assert.Equal(
                [Opcode.QuestUpdated, Opcode.PlayerLoginState, Opcode.CampaignRank, Opcode.RoomCreated, Opcode.MapUpdated, Opcode.RoomEnter, Opcode.CampaignNodeList, Opcode.CampaignFog, Opcode.PlayerMovie],
                opcodes[^9..]);
            Assert.Empty(packets[^7].Body);

            var playerMsg = Serializer.Deserialize<PlayerMsg>(packets[0].Body);

            Assert.Equal((playerId, "Novato", 0, 1), (playerMsg.PlayerId, playerMsg.NickName, playerMsg.NoviceProcess, playerMsg.Grades));
            Assert.Equal(255, playerMsg.QuestSite.Length);
            Assert.Equal((0, 6, 1, 3), (playerMsg.Sex, playerMsg.Pic, playerMsg.Camp, playerMsg.Job));
            Assert.Equal(200, playerMsg.Weary);

            var buildings = Serializer.Deserialize<BuildingInfoListMsg>(packets[opcodes.IndexOf(Opcode.LoadBuild)].Body);
            var orders = Serializer.Deserialize<BuildOrderList>(packets[opcodes.IndexOf(Opcode.LoadBuildOrder)].Body);
            var castle = Serializer.Deserialize<BaseCastleMsg>(packets[opcodes.IndexOf(Opcode.LoadCastle)].Body);

            Assert.Empty(buildings.Buildings);
            Assert.Empty(orders.BuildOrders);
            Assert.Equal((100000000 + playerId, 26, 46), (castle.MapId, castle.PosX, castle.PosY));

            var room = Serializer.Deserialize<RoomCreatedMsg>(packets[^6].Body).Room;
            var self = Assert.Single(Serializer.Deserialize<RoomEnterMsg>(packets[^4].Body).Players);
            var nodes = Serializer.Deserialize<CampaignNodeListMsg>(packets[^3].Body).Nodes;

            Assert.Equal(10001, room.campaignId);
            Assert.Equal(8, nodes.Count);
            Assert.Equal((playerId, 6, 10001), (self.PlayerId, self.TemplateId, self.CampaignId));
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }

        var stored = await database.WithDatabaseAsync(db => db.Players.Include(player => player.Castle).AsNoTracking().SingleAsync(player => player.Id == playerId));

        Assert.NotNull(stored.Castle);
        Assert.Equal(255, stored.QuestSite.Length);
    }

    [SqlServerFact]
    public async Task CompletingAPlayerThatAlreadyHasACastleChangesNothing()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var before = await database.WithDatabaseAsync(db => db.Castles.AsNoTracking().SingleAsync(castle => castle.PlayerId == playerId));

        await database.CompleteAsync(playerId);

        var after = await database.WithDatabaseAsync(db => db.Castles.AsNoTracking().SingleAsync(castle => castle.PlayerId == playerId));

        Assert.Equal((before.Id, before.PosX, before.PosY, before.Gold), (after.Id, after.PosX, after.PosY, after.Gold));
    }

    [SqlServerFact]
    public async Task AnUnregisteredPlayerIsNotCompleted()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.WithDatabaseAsync(async db =>
        {
            var player = new Player { Account = new Account { UserName = "newcomer" }, NickName = "" };
            db.Players.Add(player);
            await db.SaveChangesAsync();

            return player.Id;
        });

        await database.CompleteAsync(playerId);

        Assert.False(await database.WithDatabaseAsync(db => db.Castles.AnyAsync(castle => castle.PlayerId == playerId)));
    }

    private static Task<int> AddRegisteredWithoutCastleAsync(TestUserDatabase database) =>
        database.WithDatabaseAsync(async db =>
        {
            var player = new Player { Account = new Account { UserName = "novato" }, NickName = "Novato", Sex = 0, Pic = 6, Camp = 1, Job = 3 };
            db.Players.Add(player);
            await db.SaveChangesAsync();

            db.LoginSessions.Add(new LoginSession { PlayerId = player.Id, KeyHash = Key, ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
            await db.SaveChangesAsync();

            return player.Id;
        });
}
