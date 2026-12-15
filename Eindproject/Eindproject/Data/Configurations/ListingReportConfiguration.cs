using Eindproject.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eindproject.Data.Configurations;

public class ListingReportConfiguration : IEntityTypeConfiguration<ListingReport>
{
    public void Configure(EntityTypeBuilder<ListingReport> entity)
    {
        entity.ToTable("listing_reports", table =>
        {
            table.HasCheckConstraint(
                "CK_listing_reports_reason",
                "reason IN ('scam', 'fake', 'offensive')");
            table.HasCheckConstraint(
                "CK_listing_reports_status",
                "status IN ('pending', 'reviewed')");
        });
        entity.HasKey(report => report.Id);
        entity.Property(report => report.Id).HasColumnName("id");
        entity.Property(report => report.ListingId).HasColumnName("listing_id");
        entity.Property(report => report.ReporterId).HasColumnName("reporter_id");
        entity.Property(report => report.Reason).HasColumnName("reason").HasMaxLength(20);
        entity.Property(report => report.Status).HasColumnName("status").HasMaxLength(20);
        entity.Property(report => report.CreatedAt).HasColumnName("created_at");
        entity.Property(report => report.ReviewMessage)
            .HasColumnName("review_message")
            .HasMaxLength(1000);
        entity.Property(report => report.ReviewEmailSent)
            .HasColumnName("review_email_sent")
            .HasDefaultValue(false);
        entity.HasIndex(report => new { report.ListingId, report.ReporterId }).IsUnique();
        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(report => report.ReporterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
