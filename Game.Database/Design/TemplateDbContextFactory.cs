using Game.Database.Configuration;
using Game.Database.Templates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Game.Database.Design;

public sealed class TemplateDbContextFactory : IDesignTimeDbContextFactory<TemplateDbContext>
{
    public TemplateDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<TemplateDbContext>()
            .UseSqlServer(DesignTimeConnectionString.Resolve(DatabaseSettings.TemplateConnectionStringVariable))
            .Options);
}
