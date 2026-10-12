using com.road.yishi.proto.campaign;
using com.road.yishi.proto.chat;
using com.road.yishi.proto.item;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Tests.Integration;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.DependencyInjection;

namespace Game.Server.Tests;

public class QuestDropTests
{
    [Fact]
    public async Task AWolfDropsTwoTeethOnTheStackForWhoHasTheQuest()
    {
        var (player, session) = WolfHunter(teeth: 3, withQuest: true);

        await WinWolfAsync(player);

        var teeth = Assert.Single(player.Items.All);
        var drop = Assert.Single(Assert.IsType<ItemMovedListMsg>(session.Sent.Single(sent => sent.Opcode == Opcode.ItemMoved).Message).Moveds);

        Assert.Equal(5, teeth.Count);
        Assert.Equal((5, true), (drop.Item.Count, drop.Item.IsNew));
        Assert.Contains(session.Sent, sent => sent.Message is ChatChannelMsg { EncodeMsg: "Obtido: Dente do Lobo x2" });
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(3, false)]
    public async Task NoToothDropsWithEnoughTeethOrWithoutTheQuest(int teeth, bool withQuest)
    {
        var (player, session) = WolfHunter(teeth, withQuest);

        await WinWolfAsync(player);

        Assert.Equal(teeth, Assert.Single(player.Items.All).Count);
        Assert.DoesNotContain(session.Sent, sent => sent.Opcode == Opcode.ItemMoved);
    }

    [SqlServerFact]
    public async Task TheFirstTeethGoToANewCellOfTheBag()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        var session = new RecordingSession();
        player.Bind(session);
        player.Pawns.Recruit(101, 10101, 900, 1);
        player.Pawns.PutInArmy(101, 162);
        TestQuests.Accept(player, new PlayerQuests.Quest(90, 0, 0, 0, 0, 0, DateTime.UtcNow));
        player.Campaign.Enter(1011, 18, 86, 1001);

        await WinWolfAsync(player, database.Services.GetRequiredService<IServiceScopeFactory>());

        var teeth = Assert.Single(player.Items.All);

        Assert.Equal((2100001, 2, 0), (teeth.TemplateId, teeth.Count, teeth.Pos));
        Assert.True(Assert.Single(Assert.IsType<ItemMovedListMsg>(session.Sent.Single(sent => sent.Opcode == Opcode.ItemMoved).Message).Moveds).Item.IsNew);
    }

    private static (GamePlayer Player, RecordingSession Session) WolfHunter(int teeth, bool withQuest)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session, items: [new PlayerItems.Item(1, 2100001, 1, 0, 0, teeth, true, 0)]);
        player.Pawns.Recruit(101, 10101, 900, 1);
        player.Pawns.PutInArmy(101, 162);

        if (withQuest)
        {
            TestQuests.Accept(player, new PlayerQuests.Quest(90, 0, 0, 0, 0, 0, DateTime.UtcNow));
        }

        player.Campaign.Enter(1011, 18, 86, 1001);

        return (player, session);
    }

    private static async Task WinWolfAsync(GamePlayer player, IServiceScopeFactory? scopes = null)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await TestCampaignNodes.ArriveHandler()
            .HandleAsync(client, TestPacketHeader.For(Opcode.CampaignArrive), new CampaignReqMsg { ParaInt1 = 101102, ParaBool1 = true });
        ((RecordingSession)player.Session!).Sent.Clear();
        await TestCampaignNodes.Runner(scopes: scopes).FinishAsync(player, player.Battle.Current!, CancellationToken.None);
    }
}
