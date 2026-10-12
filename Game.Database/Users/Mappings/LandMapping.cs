using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Game.Database.Users.Mappings;

internal sealed class LandMapping : IEntityTypeConfiguration<Land>
{
    public void Configure(EntityTypeBuilder<Land> builder)
    {
        builder.ToTable(nameof(Land));

        builder.HasKey(land => new { land.PlayerId, land.LandId });
    }
}
