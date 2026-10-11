using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Game.Database.Users.Mappings;

internal sealed class AccountMapping : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable(nameof(Account));

        builder.Property(account => account.UserName).HasMaxLength(64);
        builder.Property(account => account.PasswordHash).HasMaxLength(255);
        builder.Property(account => account.WebPasswordHash).HasMaxLength(255).HasDefaultValue("");
        builder.Property(account => account.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(account => account.UserName).IsUnique();

        builder.HasMany(account => account.Players)
            .WithOne(player => player.Account)
            .HasForeignKey(player => player.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
