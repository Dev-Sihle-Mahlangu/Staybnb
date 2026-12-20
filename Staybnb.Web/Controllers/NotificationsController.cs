using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

// Notification centre (the "bell"). Everything is scoped to the logged-in user.
[Authorize]
public class NotificationsController : Controller
{
    private readonly ApplicationDbContext _db;

    public NotificationsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(string filter = "all", int? selectedId = null)
    {
        var me = User.GetUserId();
        var all = _db.Notifications.Where(n => n.UserId == me);

        var model = new NotificationsViewModel
        {
            Filter = filter,
            AllCount = await all.CountAsync(),
            UnreadCount = await all.CountAsync(n => !n.IsRead),
            ReadCount = await all.CountAsync(n => n.IsRead)
        };

        // Opening a notification marks it as read in the database.
        if (selectedId.HasValue)
        {
            var selected = await all.FirstOrDefaultAsync(n => n.Id == selectedId.Value);
            if (selected != null)
            {
                if (!selected.IsRead)
                {
                    selected.IsRead = true;
                    await _db.SaveChangesAsync();
                    model.UnreadCount = Math.Max(0, model.UnreadCount - 1);
                    model.ReadCount += 1;
                }

                model.Selected = selected;
            }
        }

        var list = all.AsNoTracking();
        if (filter == "unread") list = list.Where(n => !n.IsRead);
        else if (filter == "read") list = list.Where(n => n.IsRead);

        model.Items = await list.OrderByDescending(n => n.CreatedAt).Take(100).ToListAsync();
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> MarkRead(int id, string filter = "all")
    {
        var me = User.GetUserId();
        var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == me);
        if (notification == null) return NotFound();

        notification.IsRead = true;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { filter });
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead()
    {
        var me = User.GetUserId();
        var unread = await _db.Notifications.Where(n => n.UserId == me && !n.IsRead).ToListAsync();
        foreach (var n in unread) n.IsRead = true;
        await _db.SaveChangesAsync();

        TempData["Success"] = "All notifications marked as read.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var me = User.GetUserId();
        var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == me);
        if (notification == null) return NotFound();

        _db.Notifications.Remove(notification);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
