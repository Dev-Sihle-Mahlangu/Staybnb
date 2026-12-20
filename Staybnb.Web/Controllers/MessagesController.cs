using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.Services;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

// Database-backed inbox (no SignalR): conversations, replies and read/unread status.
[Authorize]
public class MessagesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notify;

    public MessagesController(ApplicationDbContext db, INotificationService notify)
    {
        _db = db;
        _notify = notify;
    }

    public async Task<IActionResult> Index()
    {
        var me = User.GetUserId();
        var messages = await _db.Messages.AsNoTracking()
            .Where(m => m.SenderId == me || m.ReceiverId == me)
            .OrderByDescending(m => m.Timestamp)
            .ToListAsync();

        var groups = messages.GroupBy(m => m.SenderId == me ? m.ReceiverId : m.SenderId).ToList();
        var otherIds = groups.Select(g => g.Key).ToList();
        var names = await _db.Users.AsNoTracking().Where(u => otherIds.Contains(u.Id))
            .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName }).ToListAsync();

        var model = groups.Select(g =>
        {
            var last = g.First();
            return new ConversationSummaryViewModel
            {
                OtherUserId = g.Key,
                OtherUserName = names.FirstOrDefault(n => n.Id == g.Key)?.Name ?? "Unknown user",
                LastMessage = last.Content.Length > 80 ? last.Content[..80] + "..." : last.Content,
                LastTimestamp = last.Timestamp,
                UnreadCount = g.Count(m => m.ReceiverId == me && !m.IsRead)
            };
        }).OrderByDescending(c => c.LastTimestamp).ToList();

        return View(model);
    }

    // Contact a host from a property page.
    [HttpGet]
    public async Task<IActionResult> Start(int propertyId)
    {
        var hostId = await _db.HostProperties.AsNoTracking().Where(p => p.Id == propertyId)
            .Select(p => p.HostId).FirstOrDefaultAsync();
        if (hostId == null) return NotFound();
        return RedirectToAction(nameof(Conversation), new { id = hostId });
    }

    [HttpGet]
    public async Task<IActionResult> Conversation(string id)
    {
        var me = User.GetUserId();
        var other = await _db.Users.AsNoTracking().Where(u => u.Id == id)
            .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName }).FirstOrDefaultAsync();
        if (other == null) return NotFound();
        if (!await CanMessageAsync(me, id)) return Forbid();

        // Opening the conversation marks incoming messages as read.
        var unread = await _db.Messages.Where(m => m.SenderId == id && m.ReceiverId == me && !m.IsRead).ToListAsync();
        if (unread.Count > 0)
        {
            foreach (var m in unread) m.IsRead = true;
            await _db.SaveChangesAsync();
        }

        var thread = await _db.Messages.AsNoTracking()
            .Where(m => (m.SenderId == me && m.ReceiverId == id) || (m.SenderId == id && m.ReceiverId == me))
            .OrderBy(m => m.Timestamp).ToListAsync();

        return View(new ConversationViewModel { OtherUserId = other.Id, OtherUserName = other.Name, Messages = thread });
    }

    [HttpPost]
    public async Task<IActionResult> Send(SendMessageViewModel model)
    {
        var me = User.GetUserId();

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Write a message first (max 2000 characters).";
            return RedirectToAction(nameof(Conversation), new { id = model.ReceiverId });
        }

        if (!await _db.Users.AnyAsync(u => u.Id == model.ReceiverId)) return NotFound();
        if (!await CanMessageAsync(me, model.ReceiverId)) return Forbid();

        _db.Messages.Add(new Message
        {
            SenderId = me,
            ReceiverId = model.ReceiverId,
            Content = model.Content.Trim(),
            Timestamp = DateTime.UtcNow,
            IsRead = false
        });
        await _db.SaveChangesAsync();

        var senderName = await _db.Users.AsNoTracking().Where(u => u.Id == me)
            .Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync() ?? "Someone";
        await _notify.NotifyAsync(model.ReceiverId, "New Message", $"You have a new message from {senderName}.",
            NotificationType.Message, $"/Messages/Conversation/{me}");

        return RedirectToAction(nameof(Conversation), new { id = model.ReceiverId });
    }

    /// <summary>
    /// Who may message whom: an existing conversation, a booking relationship, a guest contacting
    /// a host with an active listing, or an admin contacting anyone.
    /// </summary>
    private async Task<bool> CanMessageAsync(string me, string other)
    {
        if (me == other) return false;

        if (User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.SuperAdmin)) return true;

        if (await _db.Messages.AnyAsync(m => (m.SenderId == me && m.ReceiverId == other) || (m.SenderId == other && m.ReceiverId == me)))
            return true;

        if (await _db.Bookings.AnyAsync(b => (b.GuestId == me && b.Property!.HostId == other)
                                             || (b.GuestId == other && b.Property!.HostId == me)))
            return true;

        return User.IsInRole(RoleNames.Guest)
               && await _db.HostProperties.AnyAsync(p => p.HostId == other && p.IsActive);
    }
}
