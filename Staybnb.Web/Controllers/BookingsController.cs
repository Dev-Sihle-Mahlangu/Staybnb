using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.Services;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

// Guest-only: booking requests and booking history.
[Authorize(Roles = RoleNames.Guest)]
public class BookingsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IBookingService _bookings;

    public BookingsController(ApplicationDbContext db, IBookingService bookings)
    {
        _db = db;
        _bookings = bookings;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.GetUserId();
        var list = await _db.Bookings.AsNoTracking()
            .Include(b => b.Property).ThenInclude(p => p!.Images)
            .Include(b => b.GuestCheckIn)
            .Where(b => b.GuestId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = User.GetUserId();
        var booking = await _db.Bookings.AsNoTracking()
            .Include(b => b.Property).ThenInclude(p => p!.Images)
            .Include(b => b.Property).ThenInclude(p => p!.Host)
            .Include(b => b.Payment).Include(b => b.GuestCheckIn)
            .FirstOrDefaultAsync(b => b.Id == id && b.GuestId == userId); // ownership check
        if (booking == null) return NotFound();
        return View(booking);
    }

    // After login the browser does a GET to this URL; send the guest back to the property page.
    [HttpGet]
    public IActionResult Create(int propertyId) =>
        RedirectToAction("Details", "Properties", new { id = propertyId });

    [HttpPost]
    public async Task<IActionResult> Create(BookingRequestViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction("Details", "Properties", new { id = model.PropertyId });
        }

        var (booking, errors) = await _bookings.RequestAsync(User.GetUserId(), model);
        if (booking == null)
        {
            TempData["Error"] = string.Join(" ", errors);
            return RedirectToAction("Details", "Properties", new { id = model.PropertyId });
        }

        TempData["Success"] = $"Booking request sent. Total: {Fmt.Money(booking.TotalPrice)}. The host will respond soon.";
        return RedirectToAction(nameof(Details), new { id = booking.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _bookings.CancelAsync(id, User.GetUserId());
        if (result.Succeeded) TempData["Success"] = "Your booking was cancelled.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }
}
