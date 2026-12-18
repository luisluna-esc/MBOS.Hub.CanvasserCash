using CanvasserCash.core.Entities.Campaigns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CanvasserCash.Infrastructure.Mapping;

public class PrizeConfiguration : IEntityTypeConfiguration<Prize>
{
    public void Configure(EntityTypeBuilder<Prize> entity)
    {
        entity.ToTable("prize");
        entity.HasKey(e => e.PrizeId);
        entity.Property(e => e.PrizeId).HasColumnName("prize_id").ValueGeneratedOnAdd();
        entity.Property(e => e.CampaignId).HasColumnName("campaign_id");
        entity.Property(e => e.Name).IsRequired().HasMaxLength(150).HasColumnName("name");
        entity.Property(e => e.Description).HasMaxLength(255).HasColumnName("description");
        entity.Property(e => e.Price).HasPrecision(12, 2).HasColumnName("price");
        entity.Property(e => e.Stock).HasColumnName("stock");
        entity.Property(e => e.IsActive).HasColumnName("is_active");
    }
}
