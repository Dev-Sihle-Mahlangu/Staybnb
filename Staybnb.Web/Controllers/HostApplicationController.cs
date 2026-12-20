using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.Services;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

public class HostApplicationController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IPropertyService _properties;

    public HostApplicationController(ApplicationDbContext db, IPropertyService properties)
    {
        _db = db;
        _properties = properties;
    }

    // "Become a Host": Guests only.
    [HttpGet, Authorize(Roles = RoleNames.Guest)]
    public async Task<IActionResult> Create()
    {
        if (await HasPendingAsync())
        {
            TempData["Error"] = "You already have an application under review.";
            return RedirectToAction(nameof(Status));
        }

        return View(new PropertyFormViewModel { AvailableAmenities = await _properties.GetAmenitiesAsync() });
    }

    [HttpPost, Authorize(Roles = RoleNames.Guest)]
    [RequestSizeLimit(60 * 1024 * 1024)]
    public async Task<IActionResult> Create(PropertyFormViewModel model)
    {
        if (await HasPendingAsync())
        {
            TempData["Error"] = "You already have an application under review.";
            return RedirectToAction(nameof(Status));
        }

        if (!ModelState.IsValid)
        {
            model.AvailableAmenities = await _properties.GetAmenitiesAsync();
            return View(model);
        }

        var userId = User.GetUserId();
        var name = (await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync()) ?? "A guest";

        var (result, _) = await _properties.SubmitApplicationAsync(userId, name, model, additionalProperty: false);
        if (!result.Succeeded)
        {
            // Incomplete application (e.g. no valid image): re-show the form with feedback.
            ModelState.AddModelError(nameof(model.Images), result.Error!);
            model.AvailableAmenities = await _properties.GetAmenitiesAsync();
            return View(model);
        }

        TempData["Success"] = "Application submitted! An admin will review it shortly.";
        return RedirectToAction(nameof(Status));
    }

    // Guests and Hosts can follow the status of their applications.
    [HttpGet, Authorize(Roles = "Guest,Host")]
    public async Task<IActionResult> Status()
    {
        var userId = User.GetUserId();
        var applications = await _db.HostApplications.AsNoTracking()
            .Include(a => a.Property).ThenInclude(p => p!.Images)
            .Where(a => a.ApplicationUserId == userId)
            .OrderByDescending(a => a.AppliedAt)
            .ToListAsync();
        return View(applications);
    }

    private Task<bool> HasPendingAsync()
    {
        var userId = User.GetUserId();
        return _db.HostApplications.AnyAsync(a => a.ApplicationUserId == userId && a.Status == ApplicationStatus.Pending);
    }
}
