using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Game.Database.Users.Mappings;

internal sealed class LeedMapping : IEntityTypeConfiguration<Leed>
{
    public void Configure(EntityTypeBuilder<Leed> builder)
    {
        builder.ToTable(nameof(Leed));

        builder.HasKey(leed => new { leed.PlayerId, leed.TemplateId });
    }
}
