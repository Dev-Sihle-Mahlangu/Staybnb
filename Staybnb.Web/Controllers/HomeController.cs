using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db) => _db = db;

    // Property discovery: public for visitors and Guests. Hosts and Admins are sent to their own dashboards.
    public async Task<IActionResult> Index(string? city, string? propertyType)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole(RoleNames.Host)) return RedirectToAction("Dashboard", "Host");
            if (User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.SuperAdmin))
                return RedirectToAction("Dashboard", "Admin");
        }

        var query = _db.HostProperties.AsNoTracking().Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(city))
        {
            var term = city.Trim();
            query = query.Where(p => EF.Functions.Like(p.City, "%" + term + "%"));
        }

        if (!string.IsNullOrWhiteSpace(propertyType))
        {
            query = query.Where(p => p.PropertyType == propertyType);
        }

        var cards = await query
            .OrderByDescending(p => p.CreatedAt)
            .Take(60)
            .Select(p => new PropertyCardViewModel
            {
                Id = p.Id,
                Title = p.Title,
                City = p.City,
                PropertyType = p.PropertyType,
                PricePerNight = p.PricePerNight,
                ImageUrl = p.Images.OrderBy(i => i.Id).Select(i => i.ImageUrl).FirstOrDefault(),
                ImageCount = p.Images.Count,
                ReviewCount = p.Reviews.Count,
                AverageRating = p.Reviews.Average(r => (double?)r.Rating) ?? 0
            })
            .ToListAsync();

        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = User.GetUserId();
            var wishlisted = await _db.WishlistItems.Where(w => w.UserId == userId)
                .Select(w => w.PropertyId).ToListAsync();
            foreach (var card in cards) card.IsWishlisted = wishlisted.Contains(card.Id);
        }

        var model = new HomeIndexViewModel
        {
            Properties = cards,
            City = city,
            PropertyType = propertyType,
            Cities = await _db.HostProperties.AsNoTracking().Where(p => p.IsActive)
                .Select(p => p.City).Distinct().OrderBy(c => c).ToListAsync()
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
