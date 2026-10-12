using System.Net;
using com.road.yishi.proto.army;
using com.road.yishi.proto.item;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class ItemMoveHandlerTests
{
    private static readonly PlayerItems.Item Bow = new(10, 1012002, 1, 0, 0, 1, true, 70202);
    private static readonly PlayerItems.Item Coat = new(11, 1042002, 1, 0, 1, 1, true, 70402);
    private static readonly PlayerItems.Item Ring = new(12, 1070002, 1, 0, 3, 1, true, 70604);
    private static readonly PlayerItems.Item Sword = new(13, 1011002, 1, 0, 2, 1, true, 70102);

    [Fact]
    public async Task EquippingTheBowMovesItToTheHeroAndSendsTheHeroThenBothCells()
    {
        var (player, session) = Player(Bow);

        await MoveAsync(player, (1, 0, 0), (4, 1, 0));

        var sent = session.Sent.ToList();

        Assert.Equal([Opcode.PlayerInfo, Opcode.ArmySerial, Opcode.ItemMoved, Opcode.ItemMoved], sent.Select(packet => packet.Opcode));
        Assert.Equal(Bow with { BagType = 4, ObjectId = 1 }, Assert.Single(player.Items.All));
        Assert.Equal("/hunter_arms002", Assert.IsType<ArmyMsg>(sent[1].Message).Arm);

        var emptied = Assert.Single(Assert.IsType<ItemMovedListMsg>(sent[2].Message).Moveds);
        var equipped = Assert.Single(Assert.IsType<ItemMovedListMsg>(sent[3].Message).Moveds);

        Assert.Equal((1, 0, 0, null), (emptied.ChangeType, emptied.ChangeObjId, emptied.ChangePos, emptied.Item));
        Assert.Equal((4, 1, 0, 10, false), (equipped.ChangeType, equipped.ChangeObjId, equipped.ChangePos, equipped.Item.Id, equipped.Item.IsNew));
        Assert.True(player.Items.IsDirty);
    }

    [Theory]
    [InlineData(4, 1, 1)]
    [InlineData(4, 2, 0)]
    [InlineData(2, 0, 0)]
    [InlineData(1, 0, 42)]
    public async Task AMoveToAPlaceTheItemDoesNotFitIsIgnored(int bagType, int objectId, int pos)
    {
        var (player, session) = Player(Bow);

        await MoveAsync(player, (1, 0, 0), (bagType, objectId, pos));

        Assert.Empty(session.Sent);
        Assert.Equal(Bow, Assert.Single(player.Items.All));
    }

    [Fact]
    public async Task TheHeroCannotWearTheWeaponOfAnotherJob()
    {
        var (player, session) = Player(Sword);

        await MoveAsync(player, (1, 0, 2), (4, 1, 0));

        Assert.Empty(session.Sent);
    }

    [Fact]
    public async Task EquippingOverAnEquippedItemSwapsThemAndTheRingTakesEitherRingSlot()
    {
        var (player, session) = Player(Bow with { BagType = 4, ObjectId = 1 }, Coat, Ring);

        await MoveAsync(player, (1, 0, 3), (4, 1, 5));
        await MoveAsync(player, (1, 0, 1), (4, 1, 2));
        await MoveAsync(player, (4, 1, 0), (1, 0, 7));

        Assert.Equal(
            [(10, 1, 0, 7), (11, 4, 1, 2), (12, 4, 1, 5)],
            player.Items.All.Select(item => (item.Id, item.BagType, item.ObjectId, item.Pos)).Order());
        Assert.Equal(12, session.Sent.Count);
    }

    [Fact]
    public async Task MovingInsideTheBagSwapsTheCellsWithoutTheHero()
    {
        var (player, session) = Player(Bow, Coat);

        await MoveAsync(player, (1, 0, 0), (1, 0, 1));

        Assert.Equal([Opcode.ItemMoved, Opcode.ItemMoved], session.Sent.Select(packet => packet.Opcode));
        Assert.Equal([(10, 1), (11, 0)], player.Items.All.Select(item => (item.Id, item.Pos)));

        var origin = Assert.Single(Assert.IsType<ItemMovedListMsg>(session.Sent.First().Message).Moveds);

        Assert.Equal((0, 11), (origin.ChangePos, origin.Item.Id));
    }

    private static (GamePlayer Player, RecordingSession Session) Player(params PlayerItems.Item[] items)
    {
        var session = new RecordingSession();

        return (TestPlayers.Heroi(session, items: items), session);
    }

    private static ValueTask MoveAsync(GamePlayer player, (int BagType, int ObjectId, int Pos) from, (int BagType, int ObjectId, int Pos) to)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;
        var templates = TestTemplates.Catalog();

        return new ItemMoveHandler(
                templates,
                TestRules.Default,
                new ItemPackets(TestRules.Default),
                new ArmyPackets(templates, TestRules.Default),
                new LoginPackets(new ServerSettings(IPAddress.Loopback, 0, 4096, 1, null), new BuildQueuePackets(TimeProvider.System), templates, TimeProvider.System),
                NullLogger<ItemMoveHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.ItemMove), new ItemReqMsg
            {
                BeginBagType = from.BagType,
                BeginObjId = from.ObjectId,
                BeginPos = from.Pos,
                EndBagType = to.BagType,
                EndObjId = to.ObjectId,
                EndPos = to.Pos,
                Count = 1,
            });
    }
}
