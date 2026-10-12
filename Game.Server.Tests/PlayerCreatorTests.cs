using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.Server.Enums;
using Game.Server.Logic.Creation;
using Game.Server.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests;

public class PlayerCreatorTests
{
    private static readonly DateTime Now = new(2026, 10, 11, 19, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void BuildsTheStarterKitCapturedFromTheOriginalServer()
    {
        using var creator = CreatorWith(TestRules.Default.StarterKit.Buildings.Value.Select(building => building.TemplateId));

        var player = creator.Value.Build(TestRules.Default.StarterKit, new Account { UserName = "dev" }, "Heroi", Now);

        Assert.Equal("Heroi", player.NickName);
        Assert.Equal(7, player.Grades);
        Assert.Equal(25500, player.NoviceProcess);
        Assert.Equal(255, player.QuestSite.Length);
        Assert.Equal("0002002080100E0820", Convert.ToHexString(player.QuestSite[..9]));

        var castle = PlayerCreator.NewCastle(TestRules.Default.StarterKit, "Heroi", 7, Now);

        Assert.Null(player.Castle);
        Assert.Equal("Heroi", castle.Name);
        Assert.Equal((100000007, 26, 46), (castle.MapId, castle.PosX, castle.PosY));
        Assert.Equal(500, castle.LeftEnergy);
        Assert.Equal(
            [(40201, 0, 0), (120101, 900, 0), (90103, 0, 5)],
            castle.Buildings.Select(building => (building.TemplateId, building.Property1, building.Property2)));

        var order = Assert.Single(player.BuildOrders);

        Assert.Equal((1, 1, 0, Now), (order.OrderId, order.OrderType, order.NeedTime, order.BeginTime));
    }

    [Fact]
    public void BuildsAFreshAccountAtTheStartOfTheTrainingCampaignWithoutBuildings()
    {
        using var creator = CreatorWith([]);

        var player = creator.Value.Build(TestRules.Default.NewAccountKit, new Account { UserName = "dev" }, "Novato", Now);

        Assert.Equal((0, 1, 0, 0), (player.NoviceProcess, player.Grades, player.Gp, player.GiftToken));
        Assert.Equal((1, 2, 1, 2), (player.Sex, player.Pic, player.Camp, player.Job));
        Assert.Equal(new byte[255], player.QuestSite);

        var castle = PlayerCreator.NewCastle(TestRules.Default.NewAccountKit, "Novato", 37, Now);

        Assert.Equal((100000037, 26, 46), (castle.MapId, castle.PosX, castle.PosY));
        Assert.Equal((0, 0), (castle.Gold, castle.Crystals));
        Assert.Empty(castle.Buildings);
        Assert.Empty(player.BuildOrders);
    }

    [Fact]
    public void RefusesToBuildWhenAStarterBuildingHasNoTemplate()
    {
        using var creator = CreatorWith([40201]);

        Assert.Throws<KeyNotFoundException>(() => creator.Value.Build(TestRules.Default.StarterKit, new Account(), "Heroi", Now));
    }

    [Theory]
    [InlineData("dev", "", PlayerCreationFailure.InvalidNickName)]
    [InlineData("dev", "Teste!", PlayerCreationFailure.InvalidNickName)]
    [InlineData("dev", "123456789012345678901234567890123", PlayerCreationFailure.InvalidNickName)]
    [InlineData("  ", "Heroi", PlayerCreationFailure.InvalidUserName)]
    public async Task RejectsInvalidNamesBeforeTouchingTheDatabase(string userName, string nickName, PlayerCreationFailure expected)
    {
        using var creator = CreatorWith([]);

        var result = await creator.Value.CreateAsync(userName, nickName, TestRules.Default.StarterKit, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(expected, result.Failure);
    }

    private static DisposableCreator CreatorWith(IEnumerable<int> buildingTemplateIds)
    {
        using var templateContext = new TemplateDbContext(new DbContextOptionsBuilder<TemplateDbContext>()
            .UseSqlServer("Server=model-only;Database=model-only;")
            .Options);

        var buildings = buildingTemplateIds
            .Select((templateId, index) => (object)new BuildingTempInfo { RowNumber = index + 1, TemplateId = templateId })
            .ToList();

        var catalog = new TemplateCatalog();
        catalog.Load(templateContext.Model, TemplateTables.All.ToDictionary(
            table => table.EntityType,
            table => table.EntityType == typeof(BuildingTempInfo) ? buildings : (IReadOnlyList<object>)[]));

        var userContext = new UserDbContext(new DbContextOptionsBuilder<UserDbContext>()
            .UseSqlServer("Server=never-opened;Database=never-opened;")
            .Options);

        return new DisposableCreator(
            new PlayerCreator(userContext, catalog, TimeProvider.System, NullLogger<PlayerCreator>.Instance),
            userContext);
    }

    private sealed class DisposableCreator(PlayerCreator value, IDisposable context) : IDisposable
    {
        public PlayerCreator Value { get; } = value;

        public void Dispose() => context.Dispose();
    }
}
