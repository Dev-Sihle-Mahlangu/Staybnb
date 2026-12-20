using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Models;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Services;

public interface IBookingService
{
    Task<bool> HasConflictAsync(int propertyId, DateTime checkIn, DateTime checkOut, int? excludeBookingId = null);
    Task<(Booking? Booking, List<string> Errors)> RequestAsync(string guestId, BookingRequestViewModel model);
    Task<ServiceResult> ApproveAsync(int bookingId, string hostId);
    Task<ServiceResult> RejectAsync(int bookingId, string hostId);
    Task<ServiceResult> CancelAsync(int bookingId, string guestId);
    Task<ServiceResult> MarkCheckedInAsync(int bookingId, string hostId);
    Task<ServiceResult> CompleteAsync(int bookingId, string hostId);
}

/// <summary>
/// Owns booking validation and the status workflow:
/// Pending -> Approved -> CheckedIn -> Completed (or Rejected / Cancelled).
/// Ownership is checked here, not only in the UI.
/// </summary>
public class BookingService : IBookingService
{
    private readonly ApplicationDbContext _db;
    private readonly IActivityLogService _log;
    private readonly INotificationService _notify;

    public BookingService(ApplicationDbContext db, IActivityLogService log, INotificationService notify)
    {
        _db = db;
        _log = log;
        _notify = notify;
    }

    public Task<bool> HasConflictAsync(int propertyId, DateTime checkIn, DateTime checkOut, int? excludeBookingId = null) =>
        _db.Bookings.AnyAsync(b =>
            b.PropertyId == propertyId
            && (b.Status == BookingStatus.Approved || b.Status == BookingStatus.CheckedIn)
            && b.CheckInDate < checkOut
            && b.CheckOutDate > checkIn
            && (excludeBookingId == null || b.Id != excludeBookingId));

    public async Task<(Booking? Booking, List<string> Errors)> RequestAsync(string guestId, BookingRequestViewModel model)
    {
        var errors = new List<string>();

        var property = await _db.HostProperties.FirstOrDefaultAsync(p => p.Id == model.PropertyId);
        if (property == null || !property.IsActive)
        {
            errors.Add("This property is not available for booking.");
            return (null, errors);
        }

        if (property.HostId == guestId) errors.Add("You cannot book your own property.");

        var checkIn = model.CheckInDate.Date;
        var checkOut = model.CheckOutDate.Date;

        if (checkIn < DateTime.Today) errors.Add("Check-in date cannot be in the past.");
        if (checkOut <= checkIn) errors.Add("Check-out must be after check-in.");

        var nights = BookingPricing.Nights(checkIn, checkOut);
        if (nights > BookingPricing.MaxNights) errors.Add($"Stays are limited to {BookingPricing.MaxNights} nights.");

        if (model.GuestCount < 1 || model.GuestCount > property.MaxGuests)
            errors.Add($"This property sleeps up to {property.MaxGuests} guests.");

        if (errors.Count == 0 && await HasConflictAsync(property.Id, checkIn, checkOut))
            errors.Add("Those dates are no longer available. Please choose different dates.");

        if (errors.Count > 0) return (null, errors);

        // The client never supplies prices: everything is recalculated on the server.
        var price = BookingPricing.Calculate(property.PricePerNight, nights, property.CleaningFee);

        var booking = new Booking
        {
            PropertyId = property.Id,
            GuestId = guestId,
            CheckInDate = checkIn,
            CheckOutDate = checkOut,
            GuestCount = model.GuestCount,
            CleaningFee = price.CleaningFee,
            ServiceFee = price.ServiceFee,
            TotalPrice = price.Total,
            Status = BookingStatus.Pending,
            Payment = new Payment { Amount = price.Total, Status = PaymentStatus.Pending }
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        await _log.LogAsync(guestId, "BookingRequested", ActivityType.Booking,
            $"Booking #{booking.Id} for property #{property.Id}, {nights} night(s)");
        await _notify.NotifyAsync(property.HostId, "New booking request",
            $"A guest requested '{property.Title}' for {checkIn:dd MMM} - {checkOut:dd MMM yyyy}.",
            NotificationType.Booking, $"/Host/BookingDetails/{booking.Id}");

        return (booking, errors);
    }

    public async Task<ServiceResult> ApproveAsync(int bookingId, string hostId)
    {
        var booking = await LoadForHostAsync(bookingId, hostId);
        if (booking == null) return ServiceResult.Fail("Booking not found.");
        if (booking.Status != BookingStatus.Pending) return ServiceResult.Fail("Only pending requests can be approved.");

        if (await HasConflictAsync(booking.PropertyId, booking.CheckInDate, booking.CheckOutDate, booking.Id))
            return ServiceResult.Fail("These dates overlap with another approved booking.");

        booking.Status = BookingStatus.Approved;
        booking.DecisionAt = DateTime.UtcNow;
        // Payments are simulated for this assignment: approval marks the payment as Paid.
        if (booking.Payment != null) booking.Payment.Status = PaymentStatus.Paid;
        await _db.SaveChangesAsync();

        await _log.LogAsync(hostId, "BookingApproved", ActivityType.Booking, $"Booking #{booking.Id} Pending -> Approved");
        await _notify.NotifyAsync(booking.GuestId, "Booking Approved",
            $"Your booking for '{booking.Property!.Title}' was approved. Complete your online check-in before you arrive.",
            NotificationType.Booking, $"/Bookings/Details/{booking.Id}");

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectAsync(int bookingId, string hostId)
    {
        var booking = await LoadForHostAsync(bookingId, hostId);
        if (booking == null) return ServiceResult.Fail("Booking not found.");
        if (booking.Status != BookingStatus.Pending) return ServiceResult.Fail("Only pending requests can be rejected.");

        booking.Status = BookingStatus.Rejected;
        booking.DecisionAt = DateTime.UtcNow;
        if (booking.Payment != null) booking.Payment.Status = PaymentStatus.Cancelled;
        await _db.SaveChangesAsync();

        await _log.LogAsync(hostId, "BookingRejected", ActivityType.Booking, $"Booking #{booking.Id} Pending -> Rejected");
        await _notify.NotifyAsync(booking.GuestId, "Booking Declined",
            $"Your request for '{booking.Property!.Title}' was declined by the host.",
            NotificationType.Booking, $"/Bookings/Details/{booking.Id}");

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelAsync(int bookingId, string guestId)
    {
        var booking = await _db.Bookings
            .Include(b => b.Property).Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.GuestId == guestId);
        if (booking == null) return ServiceResult.Fail("Booking not found.");
        if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Approved)
            return ServiceResult.Fail("This booking can no longer be cancelled.");

        var previous = booking.Status;
        booking.Status = BookingStatus.Cancelled;
        booking.DecisionAt = DateTime.UtcNow;
        if (booking.Payment != null)
            booking.Payment.Status = previous == BookingStatus.Approved ? PaymentStatus.Refunded : PaymentStatus.Cancelled;
        await _db.SaveChangesAsync();

        await _log.LogAsync(guestId, "BookingCancelled", ActivityType.Booking, $"Booking #{booking.Id} {previous} -> Cancelled");
        await _notify.NotifyAsync(booking.Property!.HostId, "Booking cancelled",
            $"A guest cancelled their booking for '{booking.Property.Title}'.",
            NotificationType.Booking, $"/Host/BookingDetails/{booking.Id}");

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> MarkCheckedInAsync(int bookingId, string hostId)
    {
        var booking = await LoadForHostAsync(bookingId, hostId, includeCheckIn: true);
        if (booking == null) return ServiceResult.Fail("Booking not found.");
        if (booking.Status != BookingStatus.Approved) return ServiceResult.Fail("Only approved bookings can be checked in.");
        if (booking.GuestCheckIn == null || booking.GuestCheckIn.Status != CheckInStatus.Verified)
            return ServiceResult.Fail("The guest's check-in must be verified before checking them in.");

        booking.Status = BookingStatus.CheckedIn;
        booking.GuestCheckIn.Status = CheckInStatus.Completed;
        await _db.SaveChangesAsync();

        await _log.LogAsync(hostId, "BookingCheckedIn", ActivityType.Booking, $"Booking #{booking.Id} Approved -> CheckedIn");
        await _notify.NotifyAsync(booking.GuestId, "You're checked in",
            $"Welcome to '{booking.Property!.Title}'. Enjoy your stay!",
            NotificationType.CheckIn, $"/Bookings/Details/{booking.Id}");

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CompleteAsync(int bookingId, string hostId)
    {
        var booking = await LoadForHostAsync(bookingId, hostId);
        if (booking == null) return ServiceResult.Fail("Booking not found.");
        if (booking.Status != BookingStatus.CheckedIn) return ServiceResult.Fail("Only checked-in stays can be completed.");

        booking.Status = BookingStatus.Completed;
        await _db.SaveChangesAsync();

        await _log.LogAsync(hostId, "BookingCompleted", ActivityType.Booking, $"Booking #{booking.Id} CheckedIn -> Completed");
        await _notify.NotifyAsync(booking.GuestId, "Stay completed",
            $"Thanks for staying at '{booking.Property!.Title}'. You can now leave a review.",
            NotificationType.Booking, $"/Properties/Details/{booking.PropertyId}");

        return ServiceResult.Ok();
    }

    private Task<Booking?> LoadForHostAsync(int bookingId, string hostId, bool includeCheckIn = false)
    {
        var query = _db.Bookings.Include(b => b.Property).Include(b => b.Payment).AsQueryable();
        if (includeCheckIn) query = query.Include(b => b.GuestCheckIn);
        // Ownership check: the booking must belong to a property owned by this host.
        return query.FirstOrDefaultAsync(b => b.Id == bookingId && b.Property!.HostId == hostId);
    }
}
