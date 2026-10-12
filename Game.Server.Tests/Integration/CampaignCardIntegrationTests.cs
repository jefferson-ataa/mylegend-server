using com.road.yishi.proto.campaign;
using com.road.yishi.proto.chat;
using com.road.yishi.proto.item;
using Game.Database.Users;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Logic;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ProtoBuf;

namespace Game.Server.Tests.Integration;

public class CampaignCardIntegrationTests
{
    [SqlServerFact]
    public async Task TheCardGivesOneItemOfTheCampaignListOnceLikeTheCapture()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        var session = new RecordingSession();
        player.Bind(session);
        player.Campaign.Enter(1011, 18, 86, 1001);
        player.Campaign.OfferCards();

        await TakeAsync(database, player, index: 0);
        await TakeAsync(database, player, index: 1);

        var gem = Assert.Single(player.Items.All);
        var sent = session.Sent.ToList();

        Assert.Equal((2040101, true), (gem.TemplateId, gem.Bind));
        Assert.Equal(1, await database.WithDatabaseAsync(db => db.Items.CountAsync(item => item.PlayerId == playerId)));
        Assert.Equal([Opcode.ItemMoved, Opcode.CampaignCardTaken, Opcode.ChatChannel], sent.Select(packet => packet.Opcode));

        var card = Assert.IsType<CampaignTakeCardsMsg>(sent[1].Message);

        Assert.Equal((playerId, "Heroi", false, 0, 2040101, 1, true), (card.PlayerId, card.Name, card.Pay, card.Index, card.TemplateId, card.Count, card.Bind));
        Assert.True(Assert.Single(Assert.IsType<ItemMovedListMsg>(sent[0].Message).Moveds).Item.IsNew);
        Assert.Equal("08031A1E4F627469646F3A2047656D6120646120536F727465204E762E2031207831", Serialize(Assert.IsType<ChatChannelMsg>(sent[2].Message)));
    }

    private static async Task TakeAsync(TestUserDatabase database, GamePlayer player, int index)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await using var scope = database.Services.CreateAsyncScope();

        await new CampaignCardHandler(
                TestTemplates.Catalog(),
                TestRules.Default,
                new ItemCreator(scope.ServiceProvider.GetRequiredService<UserDbContext>(), TestRules.Default, new Random(0), NullLogger<ItemCreator>.Instance),
                new ItemPackets(TestRules.Default),
                new LastChoice(),
                NullLogger<CampaignCardHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignCardTake), new CampaignReqMsg { ParaInt1 = player.PlayerId, ParaInt2 = index });
    }

    private static string Serialize<TMessage>(TMessage message)
    {
        using var stream = new MemoryStream();
        Serializer.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }

    private sealed class LastChoice : Random
    {
        public override int Next(int maxValue) => maxValue - 1;
    }
}
