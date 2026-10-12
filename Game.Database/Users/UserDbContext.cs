using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Users;

public sealed class UserDbContext(DbContextOptions<UserDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Player> Players => Set<Player>();

    public DbSet<LoginSession> LoginSessions => Set<LoginSession>();

    public DbSet<Castle> Castles => Set<Castle>();

    public DbSet<Building> Buildings => Set<Building>();

    public DbSet<BuildOrder> BuildOrders => Set<BuildOrder>();

    public DbSet<Quest> Quests => Set<Quest>();

    public DbSet<Leed> Leeds => Set<Leed>();

    public DbSet<CampaignRank> CampaignRanks => Set<CampaignRank>();

    public DbSet<Pawn> Pawns => Set<Pawn>();

    public DbSet<Land> Lands => Set<Land>();

    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(UserDbContext).Assembly,
            type => type.Namespace == typeof(Mappings.AccountMapping).Namespace);
}
