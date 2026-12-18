using CanvasserCash.core.Entities.Campaigns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CanvasserCash.Infrastructure.Mapping;

public class RedemptionConfiguration : IEntityTypeConfiguration<Redemption>
{
    public void Configure(EntityTypeBuilder<Redemption> entity)
    {
        entity.ToTable("redemption");
        entity.HasKey(e => e.RedemptionId);
        entity.Property(e => e.RedemptionId).HasColumnName("redemption_id").ValueGeneratedOnAdd();
        entity.Property(e => e.CanvasserId).HasColumnName("canvasser_id");
        entity.Property(e => e.PrizeId).HasColumnName("prize_id");
        entity.Property(e => e.Quantity).HasColumnName("quantity");
        entity.Property(e => e.UnitPrice).HasPrecision(12, 2).HasColumnName("unit_price");
        entity.Property(e => e.Total).HasPrecision(12, 2).HasColumnName("total");
        entity.Property(e => e.RedemptionDate).HasColumnName("redemption_date");
        entity.Property(e => e.Notes).HasMaxLength(255).HasColumnName("notes");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp without time zone");
        entity.Property(e => e.CreatedById).HasColumnName("created_by");
    }
}
