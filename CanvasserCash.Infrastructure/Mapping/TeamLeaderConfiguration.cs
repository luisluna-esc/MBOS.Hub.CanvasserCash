using CanvasserCash.core.Entities.Campaigns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CanvasserCash.Infrastructure.Mapping;

public class TeamLeaderConfiguration : IEntityTypeConfiguration<TeamLeader>
{
    public void Configure(EntityTypeBuilder<TeamLeader> entity)
    {
        entity.ToTable("team_leader");
        entity.HasKey(e => new { e.TeamId, e.AppUserId });
        entity.Property(e => e.TeamId).HasColumnName("team_id");
        entity.Property(e => e.AppUserId).HasColumnName("app_user_id");
    }
}
