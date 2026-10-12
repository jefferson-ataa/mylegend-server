using Game.Database.Users;
using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Tests;

public class UserDbContextModelTests
{
    [Fact]
    public void MigrationsAreUpToDateWithTheModel()
    {
        using var context = CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Theory]
    [InlineData(typeof(Account))]
    [InlineData(typeof(Player))]
    [InlineData(typeof(LoginSession))]
    [InlineData(typeof(Castle))]
    [InlineData(typeof(Building))]
    [InlineData(typeof(BuildOrder))]
    public void TablesAreNamedAfterTheEntity(Type entityType)
    {
        using var context = CreateContext();

        Assert.Equal(entityType.Name, context.Model.FindEntityType(entityType)!.GetTableName());
    }

    [Fact]
    public void HoldsOnlyUserTables()
    {
        using var context = CreateContext();

        Assert.Equal(
            ["Account", "BuildOrder", "Building", "CampaignRank", "Castle", "Item", "Land", "Leed", "LoginSession", "Pawn", "Player", "Quest"],
            context.Model.GetEntityTypes().Select(entity => entity.ClrType.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void LoginSessionKeyHashIsAFixedLengthMd5()
    {
        using var context = CreateContext();

        var keyHash = context.Model.FindEntityType(typeof(LoginSession))!.FindProperty(nameof(LoginSession.KeyHash))!;

        Assert.Equal(32, keyHash.GetMaxLength());
        Assert.True(keyHash.IsFixedLength());
        Assert.False(keyHash.IsUnicode());
    }

    private static UserDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<UserDbContext>()
            .UseSqlServer("Server=model-only;Database=model-only;")
            .Options);
}
