using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

// Guest-only area. Hosts and Admins are denied by the role check.
[Authorize(Roles = RoleNames.Guest)]
public class GuestController : Controller
{
    private readonly ApplicationDbContext _db;

    public GuestController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Dashboard()
    {
        var userId = User.GetUserId();
        var today = DateTime.Today;

        var bookings = _db.Bookings.AsNoTracking().Where(b => b.GuestId == userId);

        var model = new GuestDashboardViewModel
        {
            Name = (await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.FirstName).FirstOrDefaultAsync()) ?? "there",
            TotalBookings = await bookings.CountAsync(),
            PendingBookings = await bookings.CountAsync(b => b.Status == BookingStatus.Pending),
            UpcomingStays = await bookings.CountAsync(b => b.Status == BookingStatus.Approved && b.CheckOutDate >= today),
            WishlistCount = await _db.WishlistItems.CountAsync(w => w.UserId == userId),
            HasPendingApplication = await _db.HostApplications.AnyAsync(a => a.ApplicationUserId == userId && a.Status == ApplicationStatus.Pending),
            Upcoming = await bookings.Include(b => b.Property).Include(b => b.GuestCheckIn)
                .Where(b => b.Status == BookingStatus.Approved && b.CheckOutDate >= today)
                .OrderBy(b => b.CheckInDate).Take(5).ToListAsync()
        };

        return View(model);
    }
}
