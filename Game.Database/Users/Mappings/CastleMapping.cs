using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Game.Database.Users.Mappings;

internal sealed class CastleMapping : IEntityTypeConfiguration<Castle>
{
    public void Configure(EntityTypeBuilder<Castle> builder)
    {
        builder.ToTable(nameof(Castle));

        builder.Property(castle => castle.Name).HasMaxLength(32);

        builder.HasIndex(castle => new { castle.MapId, castle.PosX, castle.PosY }).IsUnique();

        builder.HasMany(castle => castle.Buildings)
            .WithOne(building => building.Castle)
            .HasForeignKey(building => building.CastleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
