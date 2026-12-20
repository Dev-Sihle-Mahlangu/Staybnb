using Microsoft.AspNetCore.Identity;
using Staybnb.Web.Data;
using Staybnb.Web.Models;

namespace Staybnb.Web.Services;

public interface INotificationService
{
    Task NotifyAsync(string userId, string title, string? message, NotificationType type, string? link = null);
    Task NotifyAdminsAsync(string title, string? message, NotificationType type, string? link = null);
}

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task NotifyAsync(string userId, string title, string? message, NotificationType type, string? link = null)
    {
        _db.Notifications.Add(Create(userId, title, message, type, link));
        await _db.SaveChangesAsync();
    }

    public async Task NotifyAdminsAsync(string title, string? message, NotificationType type, string? link = null)
    {
        var admins = (await _userManager.GetUsersInRoleAsync(RoleNames.Admin))
            .Concat(await _userManager.GetUsersInRoleAsync(RoleNames.SuperAdmin))
            .GroupBy(u => u.Id)
            .Select(g => g.First())
            .ToList();

        foreach (var admin in admins)
        {
            _db.Notifications.Add(Create(admin.Id, title, message, type, link));
        }

        if (admins.Count > 0)
        {
            await _db.SaveChangesAsync();
        }
    }

    private static Notification Create(string userId, string title, string? message, NotificationType type, string? link) => new()
    {
        UserId = userId,
        Title = title.Length > 100 ? title[..100] : title,
        Message = message is { Length: > 500 } ? message[..500] : message,
        Type = type,
        Link = link,
        CreatedAt = DateTime.UtcNow
    };
}
