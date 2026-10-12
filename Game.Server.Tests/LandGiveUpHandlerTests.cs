using com.road.yishi.proto.building;
using com.road.yishi.proto.castle;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Infrastructure;
using Game.Server.Network;
using Game.Server.Packets.Handlers;
using Game.Server.Packets.Sending;
using Game.Server.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class LandGiveUpHandlerTests
{
    private static readonly OuterCityLands Lands = OuterCityLands.LoadDefault();

    [Fact]
    public void TheLandsListCarriesEachOccupiedMineWithItsYield()
    {
        var player = TestPlayers.Heroi(new RecordingSession());
        player.Lands.Occupy(853876, new DateTime(2026, 10, 11, 22, 53, 0, DateTimeKind.Utc));

        var lands = OuterCityPackets.Lands(player, Lands, TestTemplates.Catalog(), TestRules.Default.OuterCity);
        var mine = Assert.Single(lands.WildYields);

        Assert.Equal(("(16,34)", "16,34", 8, "Mina de Ouro nível 8"), (mine.WildPoxName, mine.WildPox, mine.WildGrade, mine.WildName));
        Assert.Equal((600, 43200, 100), (mine.WildYield, mine.WildRefreshTime, mine.MapId));
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}$", mine.CreateTime);
    }

    [Fact]
    public async Task GivingUpAMineFreesItAndUpdatesTheList()
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        player.Lands.Occupy(853876, DateTime.UtcNow);
        player.Lands.Occupy(853877, DateTime.UtcNow);

        await HandleAsync(player, "16,34");

        Assert.Equal([Opcode.LandGivenUp, Opcode.CastleLands], session.Sent.Select(sent => sent.Opcode));
        Assert.Equal("16,34", Assert.IsType<GiveupWildLandMsg>(session.Sent.First().Message).WildLandPos);
        Assert.Equal(["36,34"], Assert.IsType<CastleYieldMsg>(session.Sent.Last().Message).WildYields.Select(mine => mine.WildPox));
        Assert.False(player.Lands.Has(853876));
    }

    [Theory]
    [InlineData("36,34")]
    [InlineData("1,1")]
    [InlineData("")]
    public async Task CannotGiveUpALandThatIsNotTheirs(string position)
    {
        var session = new RecordingSession();
        var player = TestPlayers.Heroi(session);
        player.Lands.Occupy(853876, DateTime.UtcNow);

        await HandleAsync(player, position);

        Assert.Empty(session.Sent);
        Assert.True(player.Lands.Has(853876));
    }

    private static async Task HandleAsync(GamePlayer player, string position)
    {
        GameClient client = FakeClientFactory.Create();
        client.Player = player;

        await new LandGiveUpHandler(Lands, TestTemplates.Catalog(), TestRules.Default, NullLogger<LandGiveUpHandler>.Instance)
            .HandleAsync(client, TestPacketHeader.For(Opcode.LandGiveUp), new BuildingReqMsg { Position = position });
    }
}
