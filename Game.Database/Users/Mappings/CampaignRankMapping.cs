using Game.Database.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Game.Database.Users.Mappings;

internal sealed class CampaignRankMapping : IEntityTypeConfiguration<CampaignRank>
{
    public void Configure(EntityTypeBuilder<CampaignRank> builder)
    {
        builder.ToTable(nameof(CampaignRank));

        builder.HasKey(rank => new { rank.PlayerId, rank.CampaignId });
    }
}
