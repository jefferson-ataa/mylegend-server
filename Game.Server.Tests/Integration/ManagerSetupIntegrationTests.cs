using System.Net.Sockets;
using com.road.yishi.proto.campaign;
using com.road.yishi.proto.fashion;
using com.road.yishi.proto.leed;
using com.road.yishi.proto.player;
using Game.Database.Users.Entities;
using Game.Network.Protocol;
using Game.Server.Enums;
using Game.Server.Packets.Dispatch;
using Game.Server.Tests.TestSupport;
using ProtoBuf;

namespace Game.Server.Tests.Integration;

public class ManagerSetupIntegrationTests
{
    private const string Key = "03164f53fd73b80cfcda975c50767150";

    private static readonly byte[] Ekeys = [15, 37, 184, 242, 135, 141, 131, 131];

    [SqlServerFact]
    public async Task TheManagersOfTheBootAreAnsweredInTheCaptureOrderBeforeTheInitData()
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

            var cipher = new StreamCipher(Ekeys);
            byte[] segment =
            [
                .. TestPackets.Encrypt(
                    new StreamCipher(),
                    Opcode.LoginGateway,
                    new LoginReqMsg { Key = Key, Ekeys = Array.ConvertAll(Ekeys, value => (int)value) },
                    playerId),
                .. TestPackets.Encrypt(cipher, Opcode.LuckyRefresh, new EmptyMessage(), playerId),
                .. TestPackets.Encrypt(cipher, Opcode.RefiningSoulRefresh, new EmptyMessage(), playerId),
                .. TestPackets.Encrypt(cipher, Opcode.MountAvatarList, new EmptyMessage(), playerId),
                .. TestPackets.Encrypt(cipher, Opcode.FashionInfo, new EmptyMessage(), playerId),
                .. TestPackets.Encrypt(cipher, Opcode.ShopHasBuy, new EmptyMessage(), playerId),
                .. TestPackets.Encrypt(cipher, Opcode.InviteInfoList, new EmptyMessage(), playerId),
                .. TestPackets.Encrypt(cipher, Opcode.LoginLoadReq, new PlayerDataMsg { Castle = true, Bag = true }, playerId),
                .. TestPackets.Encrypt(cipher, Opcode.LeedClient, new ClientReqMsg { TemplateId = 1 }, playerId),
            ];

            var stream = client.GetStream();
            await stream.WriteAsync(segment);

            var packets = await TestPackets.ReadAsync(stream, Ekeys, count: 17);
            var opcodes = packets.Select(packet => (Opcode)packet.Header.Code).ToList();
            const int first = 1;

            Assert.Equal(
                [Opcode.PlayerInfo, Opcode.MountAvatarListed, Opcode.FashionBook, Opcode.ShopHasBought, Opcode.InviteInfoListed, Opcode.SendVersion],
                opcodes[..6]);
            Assert.Equal(Opcode.CastleLands, opcodes[^1]);
            Assert.Equal(0, Serializer.Deserialize<MountAvatarMsg>(packets[first].Body).soulScore);
            Assert.Equal([1090101, 1120101], Serializer.Deserialize<FashionMsg>(packets[first + 1].Body).FashionIds);
            Assert.Empty(packets[first + 2].Body);
            Assert.Empty(packets[first + 3].Body);
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }
    }
}
