using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Tests.Integration;

public class UnregisteredPlayerIntegrationTests
{
    private const string Key = "03164f53fd73b80cfcda975c50767150";

    [SqlServerFact]
    public async Task ManyAccountsCanHoldAnUnregisteredPlayerButNickNamesStayUnique()
    {
        await using var database = await TestUserDatabase.CreateAsync();

        await AddUnregisteredPlayerAsync(database, "first");
        await AddUnregisteredPlayerAsync(database, "second");
        await database.CreatePlayerAsync("Heroi");

        await Assert.ThrowsAsync<DbUpdateException>(() => database.WithDatabaseAsync(async db =>
        {
            var account = await db.Accounts.SingleAsync(account => account.UserName == "first");
            db.Players.Add(new Player { AccountId = account.Id, NickName = "Heroi" });

            return await db.SaveChangesAsync();
        }));
    }

    [SqlServerFact]
    public async Task AnUnregisteredPlayerDoesNotAuthenticateOnTheGameSocket()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await AddUnregisteredPlayerAsync(database, "newcomer");

        await database.WithDatabaseAsync(db =>
        {
            db.LoginSessions.Add(new LoginSession { PlayerId = playerId, KeyHash = Key, ExpiresAt = DateTime.UtcNow.AddMinutes(5) });

            return db.SaveChangesAsync();
        });

        Assert.False(await database.AuthenticateAsync(playerId, Key));
        Assert.True(await database.WithDatabaseAsync(db => db.LoginSessions.AnyAsync(session => session.PlayerId == playerId)));
    }

    private static Task<int> AddUnregisteredPlayerAsync(TestUserDatabase database, string userName) =>
        database.WithDatabaseAsync(async db =>
        {
            var player = new Player { Account = new Account { UserName = userName }, NickName = "" };
            db.Players.Add(player);
            await db.SaveChangesAsync();

            return player.Id;
        });
}
