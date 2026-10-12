using System.Net;
using com.road.yishi.proto.chat;
using com.road.yishi.proto.item;
using com.road.yishi.proto.player;
using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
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

public class ItemUseIntegrationTests
{
    private const string Obtained =
        "4F627469646F3A204469616D616E74652076696E63756C61646F2078322C20332C303030206F75726F2C20416E656C2056657264652078312C20456D626C656D61204272696C68616E74652078312C205061636F746520646F204E762E203130207831";

    [SqlServerFact]
    public async Task OpeningTheLevelFivePackGivesTheCapturedGoldDiamondsAndItemsAndMarksTheGrade()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var packId = await database.WithDatabaseAsync(async db =>
        {
            var pack = new Item { PlayerId = playerId, TemplateId = 2060201, BagType = 1, Pos = 0, Count = 1, Bind = true };
            db.Items.Add(pack);
            await db.SaveChangesAsync();

            return pack.Id;
        });
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        var session = new RecordingSession();
        player.Bind(session);
        var giftToken = player.Profile.GiftToken;

        await UseAsync(database, player, pos: 0);

        Assert.Equal([(2060202, 0), (1080002, 1), (1070002, 2)], player.Items.All.Select(item => (item.TemplateId, item.Pos)).OrderBy(item => item.Pos));
        Assert.Equal((giftToken + 2, 32), (player.Profile.GiftToken, player.Profile.GradeProcess));

        var sent = session.Sent.ToList();

        Assert.Equal(
            [Opcode.ItemMoved, Opcode.ArmySerial, Opcode.CastleUpdate, Opcode.ItemMoved, Opcode.ChatNotice, Opcode.PlayerInfo, Opcode.ChatChannel],
            sent.Select(packet => packet.Opcode));
        Assert.Null(Assert.Single(Assert.IsType<ItemMovedListMsg>(sent[0].Message).Moveds).Item);
        Assert.Equal([0, 1, 2], Assert.IsType<ItemMovedListMsg>(sent[3].Message).Moveds.Select(moved => moved.ChangePos));
        Assert.Equal("08071A63" + Obtained, Serialize(Assert.IsType<ChatChannelMsg>(sent[4].Message)));
        Assert.Equal("32", Assert.IsType<PlayerMsg>(sent[5].Message).GradeProcess);
        Assert.Equal("08031A63" + Obtained, Serialize(Assert.IsType<ChatChannelMsg>(sent[6].Message)));

        Assert.True(await database.Saves.SaveAsync(player, CancellationToken.None));

        var reloaded = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        Assert.DoesNotContain(reloaded.Items.All, item => item.Id == packId);
        Assert.Equal(3, reloaded.Items.All.Count);
        Assert.Equal((giftToken + 2, 32), (reloaded.Profile.GiftToken, reloaded.Profile.GradeProcess));
    }

    [Theory]
    [InlineData(1, 2060201)]
    [InlineData(0, 2060202)]
    public async Task APackThatIsNotThereOrNotYetAllowedIsNotOpened(int pos, int templateId)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, items: [new PlayerItems.Item(1, templateId, 1, 0, 0, 1, true, 0)]);

        await Handler(TestServices.OfflineItemCreator()).HandleAsync(Client(player), TestPacketHeader.For(Opcode.ItemUse), new ItemUseMsg { Pos = pos, Count = 1, BagType = 1 });

        Assert.Empty(session.Sent);
        Assert.Single(player.Items.All);
    }

    private static async Task UseAsync(TestUserDatabase database, GamePlayer player, int pos)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var creator = new ItemCreator(scope.ServiceProvider.GetRequiredService<UserDbContext>(), TestRules.Default, new Random(0), NullLogger<ItemCreator>.Instance);

        await Handler(creator).HandleAsync(Client(player), TestPacketHeader.For(Opcode.ItemUse), new ItemUseMsg { Pos = pos, Count = 1, BagType = 1 });
    }

    private static ItemUseHandler Handler(ItemCreator creator)
    {
        var templates = TestTemplates.Catalog();

        return new ItemUseHandler(
            templates,
            TestRules.Default,
            TimeProvider.System,
            creator,
            new ItemPackets(TestRules.Default),
            new ArmyPackets(templates, TestRules.Default),
            new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(TimeProvider.System), templates, TimeProvider.System),
            NullLogger<ItemUseHandler>.Instance);
    }

    private static GameClient Client(GamePlayer player)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        return client;
    }

    private static string Serialize<TMessage>(TMessage message)
    {
        using var stream = new MemoryStream();
        Serializer.Serialize(stream, message);

        return Convert.ToHexString(stream.ToArray());
    }
}
