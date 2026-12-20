using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Models;
using Staybnb.Web.Services;
using Staybnb.Web.ViewModels;
using Xunit;

namespace Staybnb.Tests;

/// <summary>Booking rules, run against the EF Core in-memory provider.</summary>
public class BookingServiceTests
{
    private sealed class NoopNotify : INotificationService
    {
        public Task NotifyAsync(string userId, string title, string? message, NotificationType type, string? link = null) => Task.CompletedTask;
        public Task NotifyAdminsAsync(string title, string? message, NotificationType type, string? link = null) => Task.CompletedTask;
    }

    private static (ApplicationDbContext Db, BookingService Service, int PropertyId) Create()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new ApplicationDbContext(options);

        db.Users.Add(new ApplicationUser { Id = "host", UserName = "host", FirstName = "H", LastName = "H" });
        db.Users.Add(new ApplicationUser { Id = "guest", UserName = "guest", FirstName = "G", LastName = "G" });
        var property = new HostProperty
        {
            Title = "Test", Description = "Test description text", Address = "1 Road", City = "Durban",
            PropertyType = "House", HostId = "host", PricePerNight = 1000m, CleaningFee = 200m,
            MaxGuests = 4, IsActive = true
        };
        db.HostProperties.Add(property);
        db.SaveChanges();

        var service = new BookingService(db, new ActivityLogService(db), new NoopNotify());
        return (db, service, property.Id);
    }

    private static BookingRequestViewModel Request(int propertyId, int fromDays, int toDays, int guests = 2) => new()
    {
        PropertyId = propertyId,
        CheckInDate = DateTime.Today.AddDays(fromDays),
        CheckOutDate = DateTime.Today.AddDays(toDays),
        GuestCount = guests
    };

    [Fact]
    public async Task Request_calculates_total_on_the_server()
    {
        var (_, service, pid) = Create();
        var (booking, errors) = await service.RequestAsync("guest", Request(pid, 5, 8));

        Assert.Empty(errors);
        Assert.NotNull(booking);
        Assert.Equal(3560m, booking!.TotalPrice);   // 3 x 1000 + 200 + 360
        Assert.Equal(BookingStatus.Pending, booking.Status);
    }

    [Fact]
    public async Task Request_rejects_past_dates_and_bad_ranges()
    {
        var (_, service, pid) = Create();

        Assert.NotEmpty((await service.RequestAsync("guest", Request(pid, -2, 1))).Errors);
        Assert.NotEmpty((await service.RequestAsync("guest", Request(pid, 5, 5))).Errors);
    }

    [Fact]
    public async Task Request_rejects_too_many_guests_and_own_property()
    {
        var (_, service, pid) = Create();

        Assert.NotEmpty((await service.RequestAsync("guest", Request(pid, 5, 7, guests: 9))).Errors);
        Assert.NotEmpty((await service.RequestAsync("host", Request(pid, 5, 7))).Errors);
    }

    [Fact]
    public async Task Overlapping_approved_booking_blocks_new_requests()
    {
        var (_, service, pid) = Create();
        var (first, _) = await service.RequestAsync("guest", Request(pid, 5, 8));
        Assert.True((await service.ApproveAsync(first!.Id, "host")).Succeeded);

        var (second, errors) = await service.RequestAsync("guest", Request(pid, 7, 10));

        Assert.Null(second);
        Assert.NotEmpty(errors);
    }

    [Fact]
    public async Task Only_the_owning_host_can_approve()
    {
        var (_, service, pid) = Create();
        var (booking, _) = await service.RequestAsync("guest", Request(pid, 5, 8));

        var result = await service.ApproveAsync(booking!.Id, "someone-else");

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Inactive_property_cannot_be_booked()
    {
        var (db, service, pid) = Create();
        (await db.HostProperties.FindAsync(pid))!.IsActive = false;
        await db.SaveChangesAsync();

        var (booking, errors) = await service.RequestAsync("guest", Request(pid, 5, 8));

        Assert.Null(booking);
        Assert.NotEmpty(errors);
    }
}
