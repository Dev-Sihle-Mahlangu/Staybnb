using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.Services;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

// Admin and SuperAdmin dashboard. Promoting users lives in UsersController (SuperAdmin only).
[Authorize(Roles = RoleNames.AdminOrSuperAdmin)]
public class AdminController : Controller
{
    private const int PageSize = 20;

    private readonly ApplicationDbContext _db;
    private readonly IHostApplicationService _applications;

    public AdminController(ApplicationDbContext db, IHostApplicationService applications)
    {
        _db = db;
        _applications = applications;
    }

    public async Task<IActionResult> Dashboard()
    {
        var userId = User.GetUserId();
        var model = new AdminDashboardViewModel
        {
            Name = (await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync()) ?? "Admin",
            IsSuperAdmin = User.IsInRole(RoleNames.SuperAdmin),
            TotalUsers = await _db.Users.CountAsync(),
            PendingApplications = await _db.HostApplications.CountAsync(a => a.Status == ApplicationStatus.Pending),
            ActiveProperties = await _db.HostProperties.CountAsync(p => p.IsActive),
            PlatformRevenue = (await _db.Payments.Where(p => p.Status == PaymentStatus.Paid).SumAsync(p => (decimal?)p.Amount)) ?? 0m,
            TotalBookings = await _db.Bookings.CountAsync(),
            PendingBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Pending),
            ApprovedHosts = await _db.HostApplications.Where(a => a.Status == ApplicationStatus.Approved)
                .Select(a => a.ApplicationUserId).Distinct().CountAsync(),
            RecentActivity = await _db.ActivityLogs.AsNoTracking().Include(l => l.User)
                .OrderByDescending(l => l.CreatedAt).Take(8).ToListAsync(),
            RecentApplications = await _db.HostApplications.AsNoTracking()
                .Include(a => a.ApplicationUser).Include(a => a.Property)
                .OrderByDescending(a => a.AppliedAt).Take(5).ToListAsync(),
            RecentBookings = await _db.Bookings.AsNoTracking()
                .Include(b => b.Guest).Include(b => b.Property)
                .OrderByDescending(b => b.CreatedAt).Take(5).ToListAsync()
        };

        return View(model);
    }

    public async Task<IActionResult> Applications(string? status)
    {
        var query = _db.HostApplications.AsNoTracking()
            .Include(a => a.ApplicationUser).Include(a => a.Property).ThenInclude(p => p!.Images)
            .AsQueryable();

        if (Enum.TryParse<ApplicationStatus>(status, out var parsed)) query = query.Where(a => a.Status == parsed);

        ViewData["Status"] = status;
        return View(await query.OrderBy(a => a.Status).ThenByDescending(a => a.AppliedAt).ToListAsync());
    }

    public async Task<IActionResult> ApplicationDetails(int id)
    {
        var application = await _db.HostApplications.AsNoTracking()
            .Include(a => a.ApplicationUser).Include(a => a.ReviewedBy)
            .Include(a => a.Property).ThenInclude(p => p!.Images)
            .Include(a => a.Property).ThenInclude(p => p!.Amenities)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (application == null) return NotFound();
        return View(application);
    }

    [HttpPost]
    public async Task<IActionResult> ApproveApplication(int id)
    {
        var result = await _applications.ApproveAsync(id, User.GetUserId());
        if (result.Succeeded) TempData["Success"] = "Application approved. The user is now a Host (Guest role removed).";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(ApplicationDetails), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RejectApplication(int id, string? reason)
    {
        var result = await _applications.RejectAsync(id, User.GetUserId(), reason);
        if (result.Succeeded) TempData["Success"] = "Application rejected.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(ApplicationDetails), new { id });
    }

    public async Task<IActionResult> ActivityLogs(ActivityType? type, string? search, int page = 1)
    {
        var query = _db.ActivityLogs.AsNoTracking().Include(l => l.User).AsQueryable();

        if (type.HasValue) query = query.Where(l => l.ActivityType == type.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(l => EF.Functions.Like(l.Action, "%" + term + "%")
                || (l.User != null && EF.Functions.Like(l.User.Email!, "%" + term + "%")));
        }

        var total = await query.CountAsync();
        page = Math.Max(1, page);

        var model = new ActivityLogsViewModel
        {
            Type = type,
            Search = search,
            Page = page,
            TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)),
            Logs = await query.OrderByDescending(l => l.CreatedAt).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync()
        };

        return View(model);
    }

    public async Task<IActionResult> Bookings()
    {
        var list = await _db.Bookings.AsNoTracking()
            .Include(b => b.Guest).Include(b => b.Property).Include(b => b.Payment)
            .OrderByDescending(b => b.CreatedAt).Take(100).ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Properties()
    {
        var list = await _db.HostProperties.AsNoTracking()
            .Include(p => p.Host).Include(p => p.Images).Include(p => p.Application)
            .OrderByDescending(p => p.CreatedAt).Take(100).ToListAsync();
        return View(list);
    }
}
