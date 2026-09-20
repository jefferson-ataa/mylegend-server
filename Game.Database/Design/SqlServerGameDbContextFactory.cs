using Game.Database.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Game.Database.Design;

// Lets `dotnet ef migrations add ... --context SqlServerGameDbContext` run without needing
// Game.Service's full DI/host wired up - only used by the EF Core CLI tooling, never referenced
// by application code.
public sealed class SqlServerGameDbContextFactory : IDesignTimeDbContextFactory<SqlServerGameDbContext>
{
    public SqlServerGameDbContext CreateDbContext(string[] args)
    {
        var connectionString = DesignTimeConnectionString.Resolve();
        var optionsBuilder = new DbContextOptionsBuilder<SqlServerGameDbContext>();

        optionsBuilder.UseSqlServer(connectionString);

        return new SqlServerGameDbContext(optionsBuilder.Options);
    }
}
