using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.Services;

namespace Staybnb.Web.Controllers;

/// <summary>
/// Serves guest identity documents. They are stored outside wwwroot and are only ever
/// returned to the guest who uploaded them or to the host of the booked property.
/// </summary>
[Authorize]
public class DocumentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _files;
    private readonly IActivityLogService _log;

    public DocumentsController(ApplicationDbContext db, IFileStorageService files, IActivityLogService log)
    {
        _db = db;
        _files = files;
        _log = log;
    }

    [HttpGet]
    public async Task<IActionResult> Open(int id)
    {
        var userId = User.GetUserId();
        var document = await _db.GuestDocuments.AsNoTracking()
            .Include(d => d.GuestCheckIn!).ThenInclude(c => c.Booking!).ThenInclude(b => b.Property)
            .FirstOrDefaultAsync(d => d.Id == id);

        var booking = document?.GuestCheckIn?.Booking;
        if (document == null || booking == null) return NotFound();

        var isUploader = booking.GuestId == userId;
        var isHost = booking.Property!.HostId == userId;
        if (!isUploader && !isHost) return Forbid();

        var path = _files.GetGuestDocumentPath(document.FileName);
        if (path == null) return NotFound();

        if (isHost) await _log.LogAsync(userId, "GuestDocumentViewed", ActivityType.CheckIn, $"Booking #{booking.Id}, document #{document.Id}");

        var contentType = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        Response.Headers["Cache-Control"] = "private, no-store";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; img-src 'self' data:; style-src 'unsafe-inline'";
        return PhysicalFile(path, contentType);
    }
}
