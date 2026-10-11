using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Game.Database.Users.Mappings;

internal sealed class LoginSessionMapping : IEntityTypeConfiguration<LoginSession>
{
    public void Configure(EntityTypeBuilder<LoginSession> builder)
    {
        builder.ToTable(nameof(LoginSession));

        builder.HasKey(session => session.PlayerId);

        builder.Property(session => session.PlayerId).ValueGeneratedNever();
        builder.Property(session => session.KeyHash).HasMaxLength(32).IsFixedLength().IsUnicode(false);
        builder.Property(session => session.IssuedAt).HasDefaultValueSql("SYSUTCDATETIME()");
    }
}
