using Game.Database.Configuration;
using Game.Database.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Game.Database.Design;

public sealed class MySqlGameDbContextFactory : IDesignTimeDbContextFactory<MySqlGameDbContext>
{
    public MySqlGameDbContext CreateDbContext(string[] args)
    {
        var connectionString = DesignTimeConnectionString.Resolve();
        var optionsBuilder = new DbContextOptionsBuilder<MySqlGameDbContext>();

        optionsBuilder.UseMySql(connectionString, MySqlServerVersionPolicy.Default);

        return new MySqlGameDbContext(optionsBuilder.Options);
    }
}
