using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Game.Database.Users.Mappings;

internal sealed class BuildOrderMapping : IEntityTypeConfiguration<BuildOrder>
{
    public void Configure(EntityTypeBuilder<BuildOrder> builder)
    {
        builder.ToTable(nameof(BuildOrder));

        builder.HasIndex(order => new { order.PlayerId, order.OrderId }).IsUnique();
    }
}
