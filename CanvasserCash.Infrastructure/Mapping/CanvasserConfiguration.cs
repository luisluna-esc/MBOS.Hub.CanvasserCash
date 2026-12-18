using CanvasserCash.core.Entities.Campaigns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CanvasserCash.Infrastructure.Mapping;

public class CanvasserConfiguration : IEntityTypeConfiguration<Canvasser>
{
    public void Configure(EntityTypeBuilder<Canvasser> entity)
    {
        entity.ToTable("canvasser");
        entity.HasKey(e => e.CanvasserId);
        entity.Property(e => e.CanvasserId).HasColumnName("canvasser_id").ValueGeneratedOnAdd();
        entity.Property(e => e.TeamId).HasColumnName("team_id");
        entity.Property(e => e.FullName).IsRequired().HasMaxLength(150).HasColumnName("full_name");
        entity.Property(e => e.DocumentNumber).HasMaxLength(30).HasColumnName("document_number");
        entity.Property(e => e.Phone).HasMaxLength(30).HasColumnName("phone");
        entity.Property(e => e.IsActive).HasColumnName("is_active");
    }
}
