using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.Services;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

// Host-only dashboard. Every action also re-checks that the record belongs to the logged-in host.
[Authorize(Roles = RoleNames.Host)]
public class HostController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IPropertyService _properties;
    private readonly IBookingService _bookings;
    private readonly ICheckInService _checkIn;
    private readonly IActivityLogService _log;

    public HostController(ApplicationDbContext db, IPropertyService properties, IBookingService bookings,
        ICheckInService checkIn, IActivityLogService log)
    {
        _db = db;
        _properties = properties;
        _bookings = bookings;
        _checkIn = checkIn;
        _log = log;
    }

    // ---------- Dashboard ----------

    public async Task<IActionResult> Dashboard()
    {
        var hostId = User.GetUserId();
        var properties = _db.HostProperties.AsNoTracking().Where(p => p.HostId == hostId);
        var bookings = _db.Bookings.AsNoTracking().Where(b => b.Property!.HostId == hostId);
        var firstDayOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);

        var model = new HostDashboardViewModel
        {
            Name = (await _db.Users.AsNoTracking().Where(u => u.Id == hostId).Select(u => u.FirstName).FirstOrDefaultAsync()) ?? "Host",
            TotalProperties = await properties.CountAsync(),
            ActiveProperties = await properties.CountAsync(p => p.IsActive),
            TotalBookings = await bookings.CountAsync(),
            PendingRequests = await bookings.CountAsync(b => b.Status == BookingStatus.Pending),
            AwaitingVerification = await bookings.CountAsync(b => b.Status == BookingStatus.Approved
                && b.GuestCheckIn != null && b.GuestCheckIn.Status == CheckInStatus.AwaitingVerification),
            TotalEarnings = (await bookings.Where(b => b.Payment != null && b.Payment.Status == PaymentStatus.Paid)
                .SumAsync(b => (decimal?)b.TotalPrice)) ?? 0m,
            ReviewCount = await _db.Reviews.CountAsync(r => r.Property!.HostId == hostId),
            AverageRating = (await _db.Reviews.Where(r => r.Property!.HostId == hostId).AverageAsync(r => (double?)r.Rating)) ?? 0,
            RecentBookings = await bookings.Include(b => b.Property).Include(b => b.Guest)
                .OrderByDescending(b => b.CreatedAt).Take(5).ToListAsync()
        };

        return View(model);
    }

    // ---------- Properties ----------

    public async Task<IActionResult> Properties()
    {
        var hostId = User.GetUserId();
        var list = await _db.HostProperties.AsNoTracking()
            .Include(p => p.Images).Include(p => p.Application)
            .Include(p => p.Bookings)
            .Where(p => p.HostId == hostId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> AddProperty() =>
        View("PropertyForm", new PropertyFormViewModel { AvailableAmenities = await _properties.GetAmenitiesAsync() });

    // A host adding another listing goes through the same admin-approved application flow.
    [HttpPost]
    [RequestSizeLimit(60 * 1024 * 1024)]
    public async Task<IActionResult> AddProperty(PropertyFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.AvailableAmenities = await _properties.GetAmenitiesAsync();
            return View("PropertyForm", model);
        }

        var userId = User.GetUserId();
        var name = (await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync()) ?? "A host";

        var (result, _) = await _properties.SubmitApplicationAsync(userId, name, model, additionalProperty: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Images), result.Error!);
            model.AvailableAmenities = await _properties.GetAmenitiesAsync();
            return View("PropertyForm", model);
        }

        TempData["Success"] = "Property submitted for admin approval.";
        return RedirectToAction(nameof(Properties));
    }

    [HttpGet]
    public async Task<IActionResult> EditProperty(int id)
    {
        var hostId = User.GetUserId();
        var property = await _db.HostProperties.AsNoTracking()
            .Include(p => p.Images).Include(p => p.Amenities).Include(p => p.Application)
            .FirstOrDefaultAsync(p => p.Id == id && p.HostId == hostId);
        if (property == null) return NotFound();

        if (property.Application is { Status: not ApplicationStatus.Approved })
        {
            TempData["Error"] = "This property can be edited once its application is approved.";
            return RedirectToAction(nameof(Properties));
        }

        return View("PropertyForm", await BuildEditModelAsync(property));
    }

    [HttpPost]
    [RequestSizeLimit(60 * 1024 * 1024)]
    public async Task<IActionResult> EditProperty(PropertyFormViewModel model)
    {
        var hostId = User.GetUserId();

        if (!ModelState.IsValid)
        {
            return View("PropertyForm", await RefreshEditModelAsync(model, hostId));
        }

        var result = await _properties.UpdatePropertyAsync(hostId, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("PropertyForm", await RefreshEditModelAsync(model, hostId));
        }

        TempData["Success"] = "Property updated.";
        return RedirectToAction(nameof(Properties));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var result = await _properties.ToggleActiveAsync(id, User.GetUserId());
        if (result.Succeeded) TempData["Success"] = "Listing status updated.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Properties));
    }

    // ---------- Booking requests ----------

    public async Task<IActionResult> Bookings(string? status)
    {
        var hostId = User.GetUserId();
        var query = _db.Bookings.AsNoTracking()
            .Include(b => b.Property).Include(b => b.Guest).Include(b => b.GuestCheckIn)
            .Where(b => b.Property!.HostId == hostId);

        if (Enum.TryParse<BookingStatus>(status, out var parsed)) query = query.Where(b => b.Status == parsed);

        ViewData["Status"] = status;
        return View(await query.OrderByDescending(b => b.CreatedAt).ToListAsync());
    }

    public async Task<IActionResult> BookingDetails(int id)
    {
        var hostId = User.GetUserId();
        var booking = await _db.Bookings.AsNoTracking()
            .Include(b => b.Property).Include(b => b.Guest).Include(b => b.Payment)
            .Include(b => b.GuestCheckIn!).ThenInclude(c => c.Documents)
            .Include(b => b.GuestCheckIn!).ThenInclude(c => c.CheckInProcess)
            .FirstOrDefaultAsync(b => b.Id == id && b.Property!.HostId == hostId); // ownership check
        if (booking == null) return NotFound();
        return View(booking);
    }

    [HttpPost]
    public async Task<IActionResult> ApproveBooking(int id)
    {
        var result = await _bookings.ApproveAsync(id, User.GetUserId());
        if (result.Succeeded) TempData["Success"] = "Booking approved. The guest has been notified.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(BookingDetails), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RejectBooking(int id)
    {
        var result = await _bookings.RejectAsync(id, User.GetUserId());
        if (result.Succeeded) TempData["Success"] = "Booking rejected. The guest has been notified.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(BookingDetails), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> MarkCheckedIn(int id)
    {
        var result = await _bookings.MarkCheckedInAsync(id, User.GetUserId());
        if (result.Succeeded) TempData["Success"] = "Guest checked in.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(BookingDetails), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> CompleteStay(int id)
    {
        var result = await _bookings.CompleteAsync(id, User.GetUserId());
        if (result.Succeeded) TempData["Success"] = "Stay marked as completed.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(BookingDetails), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> ReviewDocument(int documentId, int bookingId, bool approve, string? note)
    {
        var result = await _checkIn.ReviewDocumentAsync(documentId, User.GetUserId(), approve, note);
        if (result.Succeeded) TempData["Success"] = approve ? "Document verified." : "Document rejected. The guest was asked to upload a new one.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
    }

    // ---------- Check-in process configuration ----------

    [HttpGet]
    public async Task<IActionResult> CheckInConfig(int id)
    {
        var hostId = User.GetUserId();
        var property = await _db.HostProperties.AsNoTracking()
            .Include(p => p.CheckInProcess)
            .FirstOrDefaultAsync(p => p.Id == id && p.HostId == hostId);
        if (property == null) return NotFound();

        var process = property.CheckInProcess;
        var steps = process == null ? CheckInProcessSteps.Default() : CheckInProcessSteps.Parse(process.StepsJson);

        return View(new CheckInConfigViewModel
        {
            PropertyId = property.Id,
            PropertyTitle = property.Title,
            Title = process?.Title ?? "Check-in process",
            Rules = string.Join(Environment.NewLine, steps.Rules),
            RequiredDocuments = string.Join(Environment.NewLine, steps.RequiredDocuments)
        });
    }

    [HttpPost]
    public async Task<IActionResult> CheckInConfig(CheckInConfigViewModel model)
    {
        var hostId = User.GetUserId();
        var property = await _db.HostProperties.Include(p => p.CheckInProcess)
            .FirstOrDefaultAsync(p => p.Id == model.PropertyId && p.HostId == hostId); // ownership check
        if (property == null) return NotFound();

        if (!ModelState.IsValid)
        {
            model.PropertyTitle = property.Title;
            return View(model);
        }

        var steps = new CheckInProcessSteps
        {
            Rules = CheckInProcessSteps.SplitLines(model.Rules, 20, 300),
            RequiredDocuments = CheckInProcessSteps.SplitLines(model.RequiredDocuments, 5, 100)
        };

        if (property.CheckInProcess == null)
        {
            property.CheckInProcess = new CheckInProcess();
        }

        property.CheckInProcess.Title = model.Title.Trim();
        property.CheckInProcess.StepsJson = steps.ToJson();
        await _db.SaveChangesAsync();

        await _log.LogAsync(hostId, "CheckInProcessUpdated", ActivityType.Property, $"Property #{property.Id}");
        TempData["Success"] = "Check-in process saved.";
        return RedirectToAction(nameof(Properties));
    }

    // ---------- helpers ----------

    private async Task<PropertyFormViewModel> BuildEditModelAsync(HostProperty p) => new()
    {
        Id = p.Id,
        Title = p.Title,
        Description = p.Description,
        PricePerNight = p.PricePerNight,
        CleaningFee = p.CleaningFee,
        Address = p.Address,
        City = p.City,
        PropertyType = p.PropertyType,
        MaxGuests = p.MaxGuests,
        Bedrooms = p.Bedrooms,
        Beds = p.Beds,
        Bathrooms = p.Bathrooms,
        SelectedAmenityIds = p.Amenities.Select(a => a.Id).ToList(),
        ExistingImages = p.Images.OrderBy(i => i.Id).ToList(),
        AvailableAmenities = await _properties.GetAmenitiesAsync()
    };

    private async Task<PropertyFormViewModel> RefreshEditModelAsync(PropertyFormViewModel model, string hostId)
    {
        model.AvailableAmenities = await _properties.GetAmenitiesAsync();
        model.ExistingImages = await _db.PropertyImages.AsNoTracking()
            .Where(i => i.PropertyId == model.Id && i.Property!.HostId == hostId)
            .OrderBy(i => i.Id).ToListAsync();
        return model;
    }
}
