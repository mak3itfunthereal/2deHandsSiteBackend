using Eindproject.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eindproject.Data.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> entity)
    {
        entity.ToTable("reviews", table => table.HasCheckConstraint(
            "CK_reviews_rating", "rating >= 1 AND rating <= 5"));
        entity.HasKey(review => review.Id);
        entity.Property(review => review.Id).HasColumnName("id");
        entity.Property(review => review.OrderId).HasColumnName("order_id");
        entity.Property(review => review.ReviewerId).HasColumnName("reviewer_id");
        entity.Property(review => review.RevieweeId).HasColumnName("reviewee_id");
        entity.Property(review => review.Rating).HasColumnName("rating");
        entity.Property(review => review.Comment)
            .HasColumnName("comment")
            .HasMaxLength(1000);
        entity.Property(review => review.CreatedAt).HasColumnName("created_at");
        entity.HasIndex(review => new { review.OrderId, review.ReviewerId }).IsUnique();
        entity.HasIndex(review => review.RevieweeId);
        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(review => review.ReviewerId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(review => review.RevieweeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
