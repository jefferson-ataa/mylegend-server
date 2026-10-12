using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Game.Database.Users.Mappings;

internal sealed class PlayerMapping : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.ToTable(nameof(Player));

        builder.Property(player => player.NickName).HasMaxLength(32);
        builder.Property(player => player.QuestSite).HasDefaultValueSql("0x");
        builder.Property(player => player.FastKey).HasMaxLength(64).HasDefaultValue("");
        builder.Property(player => player.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(player => player.NickName).IsUnique().HasFilter("[NickName] <> N''");

        builder.HasOne(player => player.Castle)
            .WithOne(castle => castle.Player)
            .HasForeignKey<Castle>(castle => castle.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(player => player.LoginSession)
            .WithOne(session => session.Player)
            .HasForeignKey<LoginSession>(session => session.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(player => player.BuildOrders)
            .WithOne(order => order.Player)
            .HasForeignKey(order => order.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(player => player.Quests)
            .WithOne(quest => quest.Player)
            .HasForeignKey(quest => quest.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(player => player.CampaignRanks)
            .WithOne(rank => rank.Player)
            .HasForeignKey(rank => rank.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(player => player.Leeds)
            .WithOne(leed => leed.Player)
            .HasForeignKey(leed => leed.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(player => player.Pawns)
            .WithOne(pawn => pawn.Player)
            .HasForeignKey(pawn => pawn.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(player => player.Lands)
            .WithOne(land => land.Player)
            .HasForeignKey(land => land.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
