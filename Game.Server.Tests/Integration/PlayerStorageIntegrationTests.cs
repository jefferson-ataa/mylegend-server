using Game.Database.Users.Entities;
using Game.Server.GameObjects;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Tests.Integration;

public class PlayerStorageIntegrationTests
{
    [SqlServerFact]
    public async Task LoadsAPlayerCreatedWithTheStarterKit()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");

        var player = await database.Loads.LoadAsync(playerId, CancellationToken.None);

        Assert.NotNull(player);
        Assert.Equal("Heroi", player.Profile.NickName);
        Assert.Equal(25500, player.Profile.NoviceProcess);
        Assert.Equal(255, player.Profile.QuestSite.Length);
        Assert.Equal((100000000 + playerId, 26, 46, 500), (player.Castle.MapId, player.Castle.PosX, player.Castle.PosY, player.Castle.LeftEnergy));
        Assert.Equal([90103, 120101, 40201], player.Buildings.All.Select(building => building.TemplateId));
        Assert.Equal([901, 1201, 402], player.Buildings.All.Select(building => building.SonType));
        Assert.Equal(1, Assert.Single(player.BuildQueue.All).OrderId);
        Assert.All(player.Components, component => Assert.False(component.IsDirty));
    }

    [SqlServerFact]
    public async Task SavedChangesComeBackOnTheNextLoadWithoutTouchingOtherColumns()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var before = await database.WithDatabaseAsync(db => db.Players.AsNoTracking().SingleAsync(player => player.Id == playerId));

        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        var residence = player.Buildings.All.Single(building => building.TemplateId == 120101);
        var order = player.BuildQueue.All.Single();

        player.Profile.SetLoginState(4);
        player.Profile.SetFastKey("207,208,-1,-1,-1,");
        player.Pawns.Recruit(101, 10101, 900, 1);
        player.Castle.SetLeftEnergy(321);
        player.Buildings.Replace(residence with { Property1 = 850 });
        player.BuildQueue.Replace(order with { NeedTime = 60 });

        Assert.True(await database.Saves.SaveAsync(player, CancellationToken.None));

        var reloaded = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        Assert.Equal(4, reloaded.Profile.LoginState);
        Assert.Equal("207,208,-1,-1,-1,", reloaded.Profile.FastKey);
        Assert.Equal((10101, 900, 900), (reloaded.Pawns.Find(101)!.TemplateId, reloaded.Pawns.Find(101)!.OwnPawns, reloaded.Pawns.Population));

        reloaded.Pawns.Recruit(101, 10101, 100, 1);
        reloaded.Pawns.PutInArmy(101, 150);
        Assert.True(await database.Saves.SaveAsync(reloaded, CancellationToken.None));

        var lancers = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!.Pawns.Find(101)!;
        Assert.Equal((850, 150), (lancers.OwnPawns, lancers.InArmy));

        var occupant = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        occupant.Lands.Occupy(853876, new DateTime(2026, 10, 12, 1, 0, 0, DateTimeKind.Utc));
        Assert.True(await database.Saves.SaveAsync(occupant, CancellationToken.None));
        var landlord = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        Assert.True(landlord.Lands.Has(853876));

        landlord.Lands.GiveUp(853876);
        Assert.True(await database.Saves.SaveAsync(landlord, CancellationToken.None));
        Assert.Empty((await database.Loads.LoadAsync(playerId, CancellationToken.None))!.Lands.All);
        Assert.Equal(321, reloaded.Castle.LeftEnergy);
        Assert.Equal(850, reloaded.Buildings.All.Single(building => building.Id == residence.Id).Property1);
        Assert.Equal(60, reloaded.BuildQueue.All.Single().NeedTime);

        var after = await database.WithDatabaseAsync(db => db.Players.AsNoTracking().SingleAsync(row => row.Id == playerId));

        Assert.Equal(before.AccountId, after.AccountId);
        Assert.Equal(before.CreatedAt, after.CreatedAt);
    }

    [SqlServerFact]
    public async Task LoadsAFreshAccountWithACastleButNoBuildingsNorQueue()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Novato", newAccount: true);

        var player = await database.Loads.LoadAsync(playerId, CancellationToken.None);

        Assert.NotNull(player);
        Assert.Equal((0, 1), (player.Profile.NoviceProcess, player.Profile.Grades));
        Assert.Equal(255, player.Profile.QuestSite.Length);
        Assert.Equal((100000000 + playerId, 26, 46), (player.Castle.MapId, player.Castle.PosX, player.Castle.PosY));
        Assert.Empty(player.Buildings.All);
        Assert.Empty(player.BuildQueue.All);
    }

    [SqlServerFact]
    public async Task TheAcceptedQuestsComeBackAndSurviveASave()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var addedAt = new DateTime(2026, 10, 11, 18, 30, 0);

        await database.WithDatabaseAsync(db =>
        {
            db.Quests.Add(new Quest { PlayerId = playerId, QuestId = 60, Condition1 = 1, AddedAt = addedAt });
            db.Quests.Add(new Quest { PlayerId = playerId, QuestId = 10, AddedAt = addedAt });

            return db.SaveChangesAsync();
        });

        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        Assert.Equal([10, 60], player.Quests.All.Select(quest => quest.QuestId));
        Assert.Equal((1, addedAt), (player.Quests.Find(60)!.Condition1, player.Quests.Find(60)!.AddedAt));

        Assert.True(await database.Saves.SaveAsync(player, CancellationToken.None));
        Assert.Equal(2, await database.WithDatabaseAsync(db => db.Quests.CountAsync(quest => quest.PlayerId == playerId)));
    }

    [SqlServerFact]
    public async Task AnAcceptedQuestIsInsertedOnceAndThenUpdated()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        player.Quests.Add(new PlayerQuests.Quest(80, 0, 0, 0, 0, 0, new DateTime(2026, 10, 11, 18, 30, 0)));

        Assert.True(await database.Saves.SaveAsync(player, CancellationToken.None));
        Assert.True(player.Quests.IsStored(80));

        player.Quests.Add(new PlayerQuests.Quest(81, 0, 0, 0, 0, 0, new DateTime(2026, 10, 11, 18, 31, 0)));

        Assert.True(await database.Saves.SaveAsync(player, CancellationToken.None));

        var reloaded = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        Assert.Equal([80, 81], reloaded.Quests.All.Select(quest => quest.QuestId));
    }

    [SqlServerFact]
    public async Task AFinishedQuestLeavesTheTableAndStaysInTheBitmap()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        player.Quests.Add(new PlayerQuests.Quest(80, 0, 0, 0, 0, 0, new DateTime(2026, 10, 11, 18, 30, 0)));
        Assert.True(await database.Saves.SaveAsync(player, CancellationToken.None));

        player.Profile.FinishQuest(80);
        player.Quests.Remove(80);
        Assert.True(await database.Saves.SaveAsync(player, CancellationToken.None));

        var reloaded = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        Assert.Empty(reloaded.Quests.All);
        Assert.True(reloaded.Profile.HasFinishedQuest(80));
        Assert.True(reloaded.Profile.HasFinishedQuest(10));
    }

    [SqlServerFact]
    public async Task TheStoredItemsLoadInIdOrderAndSurviveASave()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        await database.WithDatabaseAsync(async db =>
        {
            db.Items.Add(new Item { PlayerId = playerId, TemplateId = 1012002, BagType = 1, Pos = 2, Count = 1, Bind = true, RandomSkill1 = 70202 });
            db.Items.Add(new Item { PlayerId = playerId, TemplateId = 2040101, BagType = 1, Pos = 0, Count = 3 });
            return await db.SaveChangesAsync();
        });

        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        Assert.Equal([(1012002, 2, 1, true, 70202), (2040101, 0, 3, false, 0)], player.Items.All.Select(item => (item.TemplateId, item.Pos, item.Count, item.Bind, item.RandomSkill1)));

        player.Profile.SetLoginState(4);
        Assert.True(await database.Saves.SaveAsync(player, CancellationToken.None));

        var reloaded = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;

        Assert.Equal(player.Items.All, reloaded.Items.All);
    }

    [SqlServerFact]
    public async Task AnUnknownPlayerLoadsAsNull()
    {
        await using var database = await TestUserDatabase.CreateAsync();

        Assert.Null(await database.Loads.LoadAsync(12345, CancellationToken.None));
    }

    [SqlServerFact]
    public async Task AReplacedOrderKeepsItsIdentity()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");

        var player = (await database.Loads.LoadAsync(playerId, CancellationToken.None))!;
        var order = player.BuildQueue.All.Single();

        player.BuildQueue.Replace(order with { OrderType = 2 });
        await database.Saves.SaveAsync(player, CancellationToken.None);

        var orders = await database.WithDatabaseAsync(db => db.BuildOrders.AsNoTracking().Where(row => row.PlayerId == playerId).ToListAsync());

        var saved = Assert.Single(orders);
        Assert.Equal((order.Id, 2), (saved.Id, saved.OrderType));
        Assert.IsType<PlayerBuildQueue.Order>(order);
    }
}
