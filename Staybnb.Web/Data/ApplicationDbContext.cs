using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Models;

namespace Staybnb.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<HostProperty> HostProperties => Set<HostProperty>();
    public DbSet<PropertyImage> PropertyImages => Set<PropertyImage>();
    public DbSet<Amenity> Amenities => Set<Amenity>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<HostApplication> HostApplications => Set<HostApplication>();
    public DbSet<CheckInProcess> CheckInProcesses => Set<CheckInProcess>();
    public DbSet<GuestCheckIn> GuestCheckIns => Set<GuestCheckIn>();
    public DbSet<GuestDocument> GuestDocuments => Set<GuestDocument>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<HostProperty>(e =>
        {
            e.Property(x => x.PricePerNight).HasPrecision(18, 2);
            e.Property(x => x.CleaningFee).HasPrecision(18, 2);
            e.HasOne(x => x.Host).WithMany(u => u.Properties)
                .HasForeignKey(x => x.HostId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.IsActive, x.City });

            e.HasMany(x => x.Amenities).WithMany(a => a.Properties)
                .UsingEntity<Dictionary<string, object>>(
                    "PropertyAmenities",
                    j => j.HasOne<Amenity>().WithMany().HasForeignKey("AmenityId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasOne<HostProperty>().WithMany().HasForeignKey("PropertyId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasKey("PropertyId", "AmenityId"));
        });

        builder.Entity<PropertyImage>(e =>
        {
            e.HasOne(x => x.Property).WithMany(p => p.Images)
                .HasForeignKey(x => x.PropertyId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Booking>(e =>
        {
            e.Property(x => x.CleaningFee).HasPrecision(18, 2);
            e.Property(x => x.ServiceFee).HasPrecision(18, 2);
            e.Property(x => x.TotalPrice).HasPrecision(18, 2);
            e.HasOne(x => x.Property).WithMany(p => p.Bookings)
                .HasForeignKey(x => x.PropertyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Guest).WithMany(u => u.Bookings)
                .HasForeignKey(x => x.GuestId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Payment).WithOne(p => p.Booking)
                .HasForeignKey<Payment>(p => p.BookingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.GuestCheckIn).WithOne(c => c.Booking)
                .HasForeignKey<GuestCheckIn>(c => c.BookingId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PropertyId, x.CheckInDate, x.CheckOutDate });
        });

        builder.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
        });

        builder.Entity<Review>(e =>
        {
            e.HasOne(x => x.Property).WithMany(p => p.Reviews)
                .HasForeignKey(x => x.PropertyId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Reviewer).WithMany(u => u.Reviews)
                .HasForeignKey(x => x.ReviewerId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WishlistItem>(e =>
        {
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Property).WithMany().HasForeignKey(x => x.PropertyId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.PropertyId }).IsUnique();
        });

        builder.Entity<Message>(e =>
        {
            e.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Receiver).WithMany().HasForeignKey(x => x.ReceiverId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ReceiverId, x.IsRead });
        });

        builder.Entity<ActivityLog>(e =>
        {
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.CreatedAt);
        });

        builder.Entity<Notification>(e =>
        {
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.IsRead });
        });

        builder.Entity<HostApplication>(e =>
        {
            e.HasOne(x => x.ApplicationUser).WithMany().HasForeignKey(x => x.ApplicationUserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Property).WithOne(p => p.Application)
                .HasForeignKey<HostApplication>(x => x.PropertyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedById)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.Status);
        });

        builder.Entity<CheckInProcess>(e =>
        {
            e.HasOne(x => x.Property).WithOne(p => p.CheckInProcess)
                .HasForeignKey<CheckInProcess>(x => x.PropertyId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<GuestCheckIn>(e =>
        {
            e.HasOne(x => x.CheckInProcess).WithMany(c => c.GuestCheckIns)
                .HasForeignKey(x => x.CheckInProcessId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<GuestDocument>(e =>
        {
            e.HasOne(x => x.GuestCheckIn).WithMany(c => c.Documents)
                .HasForeignKey(x => x.GuestCheckInId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
