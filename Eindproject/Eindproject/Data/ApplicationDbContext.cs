using Microsoft.EntityFrameworkCore;
using Eindproject.Models;

namespace Eindproject.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    public DbSet<IdentityDocument> IdentityDocuments => Set<IdentityDocument>();

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<ListingImage> ListingImages => Set<ListingImage>();

    public DbSet<Bid> Bids => Set<Bid>();

    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Message> Messages => Set<Message>();

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new Configurations.ReviewConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ListingReportConfiguration());

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasColumnName("id");
            entity.Property(user => user.Username).HasColumnName("username");
            entity.Property(user => user.Email).HasColumnName("email");
            entity.Property(user => user.PasswordHash).HasColumnName("password_hash");
            entity.Property(user => user.IsVerified).HasColumnName("is_verified");
            entity.Property(user => user.CreatedAt).HasColumnName("created_at");
            entity.Property(user => user.Role).HasColumnName("role");

            entity.HasOne(user => user.Profile)
                .WithOne(profile => profile.User)
                .HasForeignKey<UserProfile>(profile => profile.UserId);
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.ToTable("user_profiles");
            entity.HasKey(profile => profile.UserId);
            entity.Property(profile => profile.UserId).HasColumnName("user_id");
            entity.Property(profile => profile.Bio).HasColumnName("bio");
            entity.Property(profile => profile.AvatarUrl).HasColumnName("avatar_url");
            entity.Property(profile => profile.City).HasColumnName("city");
            entity.Property(profile => profile.PostalCode).HasColumnName("postal_code");
            entity.Property(profile => profile.CountryCode).HasColumnName("country_code");
            entity.Property(profile => profile.RatingAverage)
                .HasColumnName("rating_average")
                .HasPrecision(3, 2);
            entity.Property(profile => profile.RatingCount).HasColumnName("rating_count");
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.ToTable("password_reset_tokens");
            entity.HasKey(token => token.Id);
            entity.Property(token => token.Id).HasColumnName("id");
            entity.Property(token => token.UserId).HasColumnName("user_id");
            entity.Property(token => token.TokenHash).HasColumnName("token_hash");
            entity.Property(token => token.ExpiresAt).HasColumnName("expires_at");
            entity.Property(token => token.UsedAt).HasColumnName("used_at");
            entity.HasIndex(token => token.TokenHash).IsUnique();
        });

        modelBuilder.Entity<IdentityDocument>(entity =>
        {
            entity.ToTable("identity_documents");
            entity.HasKey(document => document.UserId);
            entity.Property(document => document.UserId).HasColumnName("user_id");
            entity.Property(document => document.DocumentData).HasColumnName("document_data");
            entity.Property(document => document.ContentType)
                .HasColumnName("content_type")
                .HasMaxLength(32);
            entity.Property(document => document.Status)
                .HasColumnName("status")
                .HasMaxLength(20);
            entity.Property(document => document.UploadedAt).HasColumnName("uploaded_at");
            entity.Property(document => document.ReviewedAt).HasColumnName("reviewed_at");
            entity.HasOne<User>()
                .WithOne()
                .HasForeignKey<IdentityDocument>(document => document.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Listing>(entity =>
        {
            entity.ToTable("listings");
            entity.HasKey(listing => listing.Id);
            entity.Property(listing => listing.Id).HasColumnName("id");
            entity.Property(listing => listing.SellerId).HasColumnName("seller_id");
            entity.Property(listing => listing.Status).HasColumnName("status").HasMaxLength(20);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(order => order.Id);
            entity.Property(order => order.Id).HasColumnName("id");
            entity.Property(order => order.ListingId).HasColumnName("listing_id");
            entity.Property(order => order.BuyerId).HasColumnName("buyer_id");
            entity.Property(order => order.Status).HasColumnName("status").HasMaxLength(20);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("categories");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.ParentId).HasColumnName("parent_id");
            entity.Property(c => c.Name).HasColumnName("name").HasMaxLength(100);
            entity.Property(c => c.Slug).HasColumnName("slug").HasMaxLength(100);

            entity.HasOne(c => c.Parent)
                .WithMany()
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Listing>(entity =>
        {
            entity.ToTable("listings");
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Id).HasColumnName("id");
            entity.Property(l => l.SellerId).HasColumnName("seller_id");
            entity.Property(l => l.CategoryId).HasColumnName("category_id");
            entity.Property(l => l.Title).HasColumnName("title").HasMaxLength(150);
            entity.Property(l => l.Description).HasColumnName("description");
            entity.Property(l => l.AskingPrice).HasColumnName("asking_price").HasPrecision(18, 2);
            entity.Property(l => l.MinBidPrice).HasColumnName("min_bid_price").HasPrecision(18, 2);
            entity.Property(l => l.AllowBidding).HasColumnName("allow_bidding");
            entity.Property(l => l.AllowDirectBuy).HasColumnName("allow_direct_buy");
            entity.Property(l => l.ItemCondition).HasColumnName("item_condition").HasMaxLength(20);
            entity.Property(l => l.Status).HasColumnName("status").HasMaxLength(20);
            entity.Property(l => l.CreatedAt).HasColumnName("created_at");
            entity.Property(l => l.UpdatedAt).HasColumnName("updated_at");

            entity.HasOne(l => l.Seller)
                .WithMany()
                .HasForeignKey(l => l.SellerId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(l => l.Category)
                .WithMany(c => c.Listings)
                .HasForeignKey(l => l.CategoryId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ListingImage>(entity =>
        {
            entity.ToTable("listing_images");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id).HasColumnName("id");
            entity.Property(i => i.ListingId).HasColumnName("listing_id");
            entity.Property(i => i.ImageUrl).HasColumnName("image_url").HasMaxLength(500);
            entity.Property(i => i.DisplayOrder).HasColumnName("display_order");

            entity.HasOne(i => i.Listing)
                .WithMany(l => l.Images)
                .HasForeignKey(i => i.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Bid>(entity =>
        {
            entity.ToTable("bids");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Id).HasColumnName("id");
            entity.Property(b => b.ListingId).HasColumnName("listing_id");
            entity.Property(b => b.BidderId).HasColumnName("bidder_id");
            entity.Property(b => b.Amount).HasColumnName("amount").HasPrecision(18, 2);
            entity.Property(b => b.Status).HasColumnName("status").HasMaxLength(20);
            entity.Property(b => b.CreatedAt).HasColumnName("created_at");

            entity.HasOne(b => b.Listing)
                .WithMany(l => l.Bids)
                .HasForeignKey(b => b.ListingId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(b => b.Bidder)
                .WithMany()
                .HasForeignKey(b => b.BidderId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.ToTable("conversations");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.ListingId).HasColumnName("listing_id");
            entity.Property(c => c.BuyerId).HasColumnName("buyer_id");
            entity.Property(c => c.CreatedAt).HasColumnName("created_at");

            entity.HasOne(c => c.Listing)
                .WithMany()
                .HasForeignKey(c => c.ListingId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(c => c.Buyer)
                .WithMany()
                .HasForeignKey(c => c.BuyerId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.ToTable("messages");
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Id).HasColumnName("id");
            entity.Property(m => m.ConversationId).HasColumnName("conversation_id");
            entity.Property(m => m.SenderId).HasColumnName("sender_id");
            entity.Property(m => m.Body).HasColumnName("body");
            entity.Property(m => m.OfferAmount).HasColumnName("offer_amount").HasPrecision(18, 2);
            entity.Property(m => m.IsRead).HasColumnName("is_read");
            entity.Property(m => m.SentAt).HasColumnName("sent_at");

            entity.HasOne(m => m.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Id).HasColumnName("id");
            entity.Property(o => o.ListingId).HasColumnName("listing_id");
            entity.Property(o => o.BuyerId).HasColumnName("buyer_id");
            entity.Property(o => o.AgreedPrice).HasColumnName("agreed_price").HasPrecision(18, 2);
            entity.Property(o => o.BuyerProtectionFee).HasColumnName("buyer_protection_fee").HasPrecision(18, 2);
            entity.Property(o => o.ShippingCost).HasColumnName("shipping_cost").HasPrecision(18, 2);
            entity.Property(o => o.DeliveryMethod).HasColumnName("delivery_method").HasMaxLength(20);
            entity.Property(o => o.ShippingCarrier).HasColumnName("shipping_carrier").HasMaxLength(50);
            entity.Property(o => o.TrackingCode).HasColumnName("tracking_code").HasMaxLength(100);
            entity.Property(o => o.ShippingAddress).HasColumnName("shipping_address").HasMaxLength(500);
            entity.Property(o => o.Status).HasColumnName("status").HasMaxLength(20);
            entity.Property(o => o.CreatedAt).HasColumnName("created_at");
            entity.Property(o => o.UpdatedAt).HasColumnName("updated_at");

            entity.HasOne(o => o.Listing)
                .WithMany()
                .HasForeignKey(o => o.ListingId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(o => o.Buyer)
                .WithMany()
                .HasForeignKey(o => o.BuyerId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Listing>(entity =>
        {
            entity.ToTable("listings");
            entity.HasKey(listing => listing.Id);
            entity.Property(listing => listing.Id).HasColumnName("id");
            entity.Property(listing => listing.SellerId).HasColumnName("seller_id");
            entity.Property(listing => listing.CategoryId).HasColumnName("category_id");
            entity.Property(listing => listing.Title).HasColumnName("title").HasMaxLength(150);
            entity.Property(listing => listing.Description).HasColumnName("description");
            entity.Property(listing => listing.AskingPrice).HasColumnName("asking_price").HasPrecision(10, 2);
            entity.Property(listing => listing.MinBidPrice).HasColumnName("min_bid_price").HasPrecision(10, 2);
            entity.Property(listing => listing.AllowBidding).HasColumnName("allow_bidding");
            entity.Property(listing => listing.AllowDirectBuy).HasColumnName("allow_direct_buy");
            entity.Property(listing => listing.ItemCondition).HasColumnName("item_condition").HasMaxLength(20);
            entity.Property(listing => listing.Status).HasColumnName("status").HasMaxLength(20);
            entity.Property(listing => listing.CreatedAt).HasColumnName("created_at");
            entity.Property(listing => listing.UpdatedAt).HasColumnName("updated_at");

            entity.HasOne(listing => listing.Seller)
                .WithMany()
                .HasForeignKey(listing => listing.SellerId);

            entity.HasOne(listing => listing.Category)
                .WithMany()
                .HasForeignKey(listing => listing.CategoryId);
        });

        modelBuilder.Entity<ListingImage>(entity =>
        {
            entity.ToTable("listing_images");
            entity.HasKey(image => image.Id);
            entity.Property(image => image.Id).HasColumnName("id");
            entity.Property(image => image.ListingId).HasColumnName("listing_id");
            entity.Property(image => image.ImageUrl).HasColumnName("image_url").HasMaxLength(500);
            entity.Property(image => image.DisplayOrder).HasColumnName("display_order");

            entity.HasOne(image => image.Listing)
                .WithMany(listing => listing.Images)
                .HasForeignKey(image => image.ListingId);
        });

        modelBuilder.Entity<Bid>(entity =>
        {
            entity.ToTable("bids");
            entity.HasKey(bid => bid.Id);
            entity.Property(bid => bid.Id).HasColumnName("id");
            entity.Property(bid => bid.ListingId).HasColumnName("listing_id");
            entity.Property(bid => bid.BidderId).HasColumnName("bidder_id");
            entity.Property(bid => bid.Amount).HasColumnName("amount").HasPrecision(10, 2);
            entity.Property(bid => bid.Status).HasColumnName("status").HasMaxLength(20);
            entity.Property(bid => bid.CreatedAt).HasColumnName("created_at");

            entity.HasOne(bid => bid.Listing)
                .WithMany(listing => listing.Bids)
                .HasForeignKey(bid => bid.ListingId);

            entity.HasOne(bid => bid.Bidder)
                .WithMany()
                .HasForeignKey(bid => bid.BidderId);
        });

        modelBuilder.Entity<Favorite>(entity =>
        {
            entity.ToTable("favorites");
            entity.HasKey(favorite => new { favorite.UserId, favorite.ListingId });
            entity.Property(favorite => favorite.UserId).HasColumnName("user_id");
            entity.Property(favorite => favorite.ListingId).HasColumnName("listing_id");
            entity.Property(favorite => favorite.CreatedAt).HasColumnName("created_at");

            entity.HasOne(favorite => favorite.User)
                .WithMany()
                .HasForeignKey(favorite => favorite.UserId);

            entity.HasOne(favorite => favorite.Listing)
                .WithMany(listing => listing.Favorites)
                .HasForeignKey(favorite => favorite.ListingId);
        });
    }
}
