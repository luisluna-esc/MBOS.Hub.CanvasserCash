using CanvasserCash.core.Entities.Campaigns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CanvasserCash.Infrastructure.Mapping;

public class CampaignConfiguration : IEntityTypeConfiguration<Campaign>
{
    public void Configure(EntityTypeBuilder<Campaign> entity)
    {
        entity.ToTable("campaign");
        entity.HasKey(e => e.CampaignId);
        entity.Property(e => e.CampaignId).HasColumnName("campaign_id").ValueGeneratedOnAdd();
        entity.Property(e => e.Name).IsRequired().HasMaxLength(150).HasColumnName("name");
        entity.Property(e => e.StartDate).HasColumnName("start_date");
        entity.Property(e => e.EndDate).HasColumnName("end_date");
        entity.Property(e => e.HourValue).HasPrecision(12, 2).HasColumnName("hour_value");
        entity.Property(e => e.PresentationValue).HasPrecision(12, 2).HasColumnName("presentation_value");
        entity.Property(e => e.BookValue).HasPrecision(12, 2).HasColumnName("book_value");
        entity.Property(e => e.BonusValue).HasPrecision(12, 2).HasColumnName("bonus_value");
        entity.Property(e => e.BonusGoal).HasMaxLength(255).HasColumnName("bonus_goal");
        entity.Property(e => e.IsActive).HasColumnName("is_active");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp without time zone");
    }
}
