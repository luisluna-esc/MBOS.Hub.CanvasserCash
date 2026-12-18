using CanvasserCash.core.Entities.Campaigns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CanvasserCash.Infrastructure.Mapping;

public class DailyReportConfiguration : IEntityTypeConfiguration<DailyReport>
{
    public void Configure(EntityTypeBuilder<DailyReport> entity)
    {
        entity.ToTable("daily_report");
        entity.HasKey(e => e.DailyReportId);
        entity.Property(e => e.DailyReportId).HasColumnName("daily_report_id").ValueGeneratedOnAdd();
        entity.Property(e => e.CanvasserId).HasColumnName("canvasser_id");
        entity.Property(e => e.ReportDate).HasColumnName("report_date");
        entity.Property(e => e.Hours).HasPrecision(6, 2).HasColumnName("hours");
        entity.Property(e => e.Presentations).HasColumnName("presentations");
        entity.Property(e => e.Books).HasColumnName("books");
        entity.Property(e => e.HasBonus).HasColumnName("has_bonus");
        entity.Property(e => e.EarnedCash).HasPrecision(12, 2).HasColumnName("earned_cash");
        entity.Property(e => e.Notes).HasMaxLength(255).HasColumnName("notes");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp without time zone");
        entity.Property(e => e.CreatedById).HasColumnName("created_by");
    }
}
