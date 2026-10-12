using com.road.yishi.proto.campaign;
using com.road.yishi.proto.chat;
using com.road.yishi.proto.item;
using Game.Server.Enums;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProtoBuf;

namespace Game.Server.Tests.Integration;

public class CampaignWeaponIntegrationTests
{
    private const string CapturedNotice = "08071A1E4F627469646F204172636F2048756E6F20646F2053616E7475C3A172696F";

    [SqlServerFact]
    public async Task TheCollectNodeGivesTheClassWeaponOnceAndStoresIt()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        var session = new RecordingSession();
        player.Bind(session);
        player.Campaign.Enter(10002, 58, 63);

        await ArriveAsync(database, player);
        await ArriveAsync(database, player);

        var item = Assert.Single(player.Items.All);
        var stored = await database.WithDatabaseAsync(db => db.Items.AsNoTracking().SingleAsync(row => row.PlayerId == playerId));

        Assert.Equal((1012002, 1, 0, 0, 1, true, 70202), (item.TemplateId, item.BagType, item.ObjectId, item.Pos, item.Count, item.Bind, item.RandomSkill1));
        Assert.Equal((item.Id, 1012002, 0), (stored.Id, stored.TemplateId, stored.Pos));
        var sent = session.Sent.ToList();

        Assert.Equal([Opcode.ItemMoved, Opcode.ChatNotice, Opcode.CampaignNodeUpdate], sent.Select(packet => packet.Opcode));

        var moved = Assert.Single(Assert.IsType<ItemMovedListMsg>(sent[0].Message).Moveds);

        Assert.Equal((item.Id, true, playerId), (moved.Item.Id, moved.Item.IsNew, moved.Item.UserId));
        Assert.Equal(CapturedNotice, Serialize(Assert.IsType<ChatChannelMsg>(sent[1].Message)));
        var opened = Assert.IsType<CampaignNodeUpdateMsg>(sent[2].Message);

        Assert.Equal((27664, 8), (opened.NodeId, opened.NodeState));
    }

    private static async Task ArriveAsync(TestUserDatabase database, Game.Server.GameObjects.GamePlayer player)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await using var scope = database.Services.CreateAsyncScope();

        await TestCampaignNodes.ArriveHandler(itemCreator: scope.ServiceProvider.GetRequiredService<ItemCreator>())
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = 1000202, ParaBool1 = true });
    }

    private static string Serialize<TMessage>(TMessage message)
    {
        using var stream = new MemoryStream();
        Serializer.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }
}
