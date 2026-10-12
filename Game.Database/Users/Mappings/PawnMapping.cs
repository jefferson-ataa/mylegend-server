using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Game.Database.Users.Mappings;

internal sealed class PawnMapping : IEntityTypeConfiguration<Pawn>
{
    public void Configure(EntityTypeBuilder<Pawn> builder)
    {
        builder.ToTable(nameof(Pawn));

        builder.HasKey(pawn => new { pawn.PlayerId, pawn.SonType });
    }
}
