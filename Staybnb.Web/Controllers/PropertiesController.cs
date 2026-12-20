using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.Services;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

public class PropertiesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IActivityLogService _log;

    public PropertiesController(ApplicationDbContext db, IActivityLogService log)
    {
        _db = db;
        _log = log;
    }

    // Public property details. Inactive listings are visible only to their host and to admins.
    public async Task<IActionResult> Details(int id)
    {
        var property = await _db.HostProperties.AsNoTracking()
            .Include(p => p.Host).Include(p => p.Images).Include(p => p.Amenities)
            .Include(p => p.Reviews).ThenInclude(r => r.Reviewer)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (property == null) return NotFound();

        var isAuthenticated = User.Identity?.IsAuthenticated == true;
        var userId = isAuthenticated ? User.GetUserId() : string.Empty;
        var isGuest = isAuthenticated && User.IsInRole(RoleNames.Guest);
        var isOwner = isAuthenticated && property.HostId == userId;
        var isAdmin = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.SuperAdmin);

        if (!property.IsActive && !isOwner && !isAdmin) return NotFound();

        var canReview = false;
        var isWishlisted = false;
        if (isGuest)
        {
            canReview = !await _db.Reviews.AnyAsync(r => r.PropertyId == id && r.ReviewerId == userId)
                        && await _db.Bookings.AnyAsync(b => b.PropertyId == id && b.GuestId == userId
                            && (b.Status == BookingStatus.CheckedIn || b.Status == BookingStatus.Completed));
            isWishlisted = await _db.WishlistItems.AnyAsync(w => w.PropertyId == id && w.UserId == userId);
        }

        var model = new PropertyDetailsViewModel
        {
            Property = property,
            HostId = property.HostId,
            HostName = property.Host?.FullName ?? "Host",
            ImageUrls = property.Images.OrderBy(i => i.Id).Select(i => i.ImageUrl).ToList(),
            Amenities = property.Amenities.OrderBy(a => a.Name).ToList(),
            Reviews = property.Reviews.OrderByDescending(r => r.CreatedAt).ToList(),
            AverageRating = property.Reviews.Count == 0 ? 0 : property.Reviews.Average(r => r.Rating),
            IsWishlisted = isWishlisted,
            CanReview = canReview,
            CanBook = property.IsActive && (!isAuthenticated || isGuest),
            Booking = new BookingRequestViewModel { PropertyId = id }
        };

        return View(model);
    }

    // JSON price quote for the booking widget. The booking itself is always re-priced on the server.
    [HttpGet]
    public async Task<IActionResult> Quote(int id, DateTime checkIn, DateTime checkOut)
    {
        var property = await _db.HostProperties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (property == null) return NotFound();

        var nights = BookingPricing.Nights(checkIn, checkOut);
        if (nights < 1) return Json(new { error = "Check-out must be after check-in." });
        if (nights > BookingPricing.MaxNights) return Json(new { error = $"Stays are limited to {BookingPricing.MaxNights} nights." });

        var price = BookingPricing.Calculate(property.PricePerNight, nights, property.CleaningFee);
        return Json(new
        {
            error = (string?)null,
            nights = price.Nights,
            pricePerNight = Fmt.Money(property.PricePerNight),
            subtotal = Fmt.Money(price.Subtotal),
            cleaningFee = Fmt.Money(price.CleaningFee),
            serviceFee = Fmt.Money(price.ServiceFee),
            total = Fmt.Money(price.Total)
        });
    }

    [HttpGet, Authorize(Roles = RoleNames.Guest)]
    public async Task<IActionResult> Wishlist()
    {
        var userId = User.GetUserId();
        var cards = await _db.WishlistItems.AsNoTracking()
            .Where(w => w.UserId == userId && w.Property!.IsActive)
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => new PropertyCardViewModel
            {
                Id = w.PropertyId,
                Title = w.Property!.Title,
                City = w.Property.City,
                PropertyType = w.Property.PropertyType,
                PricePerNight = w.Property.PricePerNight,
                ImageUrl = w.Property.Images.OrderBy(i => i.Id).Select(i => i.ImageUrl).FirstOrDefault(),
                ImageCount = w.Property.Images.Count,
                ReviewCount = w.Property.Reviews.Count,
                AverageRating = w.Property.Reviews.Average(r => (double?)r.Rating) ?? 0,
                IsWishlisted = true
            })
            .ToListAsync();

        return View(cards);
    }

    [HttpPost, Authorize(Roles = RoleNames.Guest)]
    public async Task<IActionResult> ToggleWishlist(int id, string? returnUrl)
    {
        var userId = User.GetUserId();
        if (!await _db.HostProperties.AnyAsync(p => p.Id == id && p.IsActive)) return NotFound();

        var item = await _db.WishlistItems.FirstOrDefaultAsync(w => w.UserId == userId && w.PropertyId == id);
        if (item == null) _db.WishlistItems.Add(new WishlistItem { UserId = userId, PropertyId = id });
        else _db.WishlistItems.Remove(item);
        await _db.SaveChangesAsync();

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = RoleNames.Guest)]
    public async Task<IActionResult> AddReview(int id, int rating, string? comment)
    {
        var userId = User.GetUserId();

        // Only guests with a checked-in/completed stay may review, and only once per property.
        var eligible = await _db.Bookings.AnyAsync(b => b.PropertyId == id && b.GuestId == userId
                           && (b.Status == BookingStatus.CheckedIn || b.Status == BookingStatus.Completed))
                       && !await _db.Reviews.AnyAsync(r => r.PropertyId == id && r.ReviewerId == userId);
        if (!eligible)
        {
            TempData["Error"] = "You can review a property once, after your stay.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (rating < 1 || rating > 5)
        {
            TempData["Error"] = "Choose a rating between 1 and 5.";
            return RedirectToAction(nameof(Details), new { id });
        }

        comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (comment is { Length: > 1000 }) comment = comment[..1000];

        _db.Reviews.Add(new Review { PropertyId = id, ReviewerId = userId, Rating = rating, Comment = comment });
        await _db.SaveChangesAsync();
        await _log.LogAsync(userId, "ReviewSubmitted", ActivityType.Property, $"Property #{id}, rating {rating}");

        TempData["Success"] = "Thanks for your review!";
        return RedirectToAction(nameof(Details), new { id });
    }
}
