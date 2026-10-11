using Game.Database.Users.Entities;

namespace Game.Server.Tests.Integration;

public class LoginAuthenticatorIntegrationTests
{
    private const string Key = "03164f53fd73b80cfcda975c50767150";

    [SqlServerFact]
    public async Task ASessionAuthenticatesOnceAndIsConsumed()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        await IssueAsync(database, playerId, TimeSpan.FromMinutes(5));

        Assert.True(await database.AuthenticateAsync(playerId, Key.ToUpperInvariant()));
        Assert.False(await database.AuthenticateAsync(playerId, Key));
    }

    [SqlServerFact]
    public async Task RejectsAWrongKeyAnExpiredSessionAndAnotherPlayer()
    {
        await using var database = await TestUserDatabase.CreateAsync();
        var playerId = await database.CreatePlayerAsync("Heroi");
        var otherId = await database.CreatePlayerAsync("Aliado");
        var expiredId = await database.CreatePlayerAsync("Antigo");

        await IssueAsync(database, playerId, TimeSpan.FromMinutes(5));
        await IssueAsync(database, expiredId, TimeSpan.FromMinutes(-1));

        Assert.False(await database.AuthenticateAsync(playerId, "ffffffffffffffffffffffffffffffff"));
        Assert.False(await database.AuthenticateAsync(playerId, "not-a-key"));
        Assert.False(await database.AuthenticateAsync(otherId, Key));
        Assert.False(await database.AuthenticateAsync(expiredId, Key));
        Assert.True(await database.AuthenticateAsync(playerId, Key));
    }

    [SqlServerFact]
    public async Task TrustLoginAcceptsAnyExistingPlayerOnly()
    {
        await using var database = await TestUserDatabase.CreateAsync(trustLogin: true);
        var playerId = await database.CreatePlayerAsync("Heroi");

        Assert.True(await database.AuthenticateAsync(playerId, null));
        Assert.False(await database.AuthenticateAsync(12345, null));
    }

    private static Task<int> IssueAsync(TestUserDatabase database, int playerId, TimeSpan validFor) =>
        database.WithDatabaseAsync(async db =>
        {
            db.LoginSessions.Add(new LoginSession { PlayerId = playerId, KeyHash = Key, ExpiresAt = DateTime.UtcNow.Add(validFor) });

            return await db.SaveChangesAsync();
        });
}
