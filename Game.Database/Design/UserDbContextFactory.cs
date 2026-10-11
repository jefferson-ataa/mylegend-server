using Game.Database.Configuration;
using Game.Database.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Game.Database.Design;

public sealed class UserDbContextFactory : IDesignTimeDbContextFactory<UserDbContext>
{
    public UserDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<UserDbContext>()
            .UseSqlServer(DesignTimeConnectionString.Resolve(DatabaseSettings.UserConnectionStringVariable))
            .Options);
}
