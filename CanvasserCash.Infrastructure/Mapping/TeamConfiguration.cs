using CanvasserCash.core.Entities.Campaigns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CanvasserCash.Infrastructure.Mapping;

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> entity)
    {
        entity.ToTable("team");
        entity.HasKey(e => e.TeamId);
        entity.Property(e => e.TeamId).HasColumnName("team_id").ValueGeneratedOnAdd();
        entity.Property(e => e.CampaignId).HasColumnName("campaign_id");
        entity.Property(e => e.Name).IsRequired().HasMaxLength(100).HasColumnName("name");
        entity.Property(e => e.LeaderUserId).HasColumnName("leader_user_id");
        entity.Property(e => e.IsActive).HasColumnName("is_active");
    }
}
