using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates;

public sealed class TemplateDbContext(DbContextOptions<TemplateDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var table in TemplateTables.All)
        {
            modelBuilder.Entity(table.EntityType);
        }
    }
}
