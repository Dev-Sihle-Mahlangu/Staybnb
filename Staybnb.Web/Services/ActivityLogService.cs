using Staybnb.Web.Data;
using Staybnb.Web.Models;

namespace Staybnb.Web.Services;

public interface IActivityLogService
{
    Task LogAsync(string? userId, string action, ActivityType type, string? details = null);
}

/// <summary>
/// Writes audit entries. Callers must only pass non-sensitive details (ids, statuses) -
/// never passwords, tokens or identity document contents.
/// </summary>
public class ActivityLogService : IActivityLogService
{
    private readonly ApplicationDbContext _db;

    public ActivityLogService(ApplicationDbContext db) => _db = db;

    public async Task LogAsync(string? userId, string action, ActivityType type, string? details = null)
    {
        _db.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = action.Length > 100 ? action[..100] : action,
            ActivityType = type,
            Details = details is { Length: > 500 } ? details[..500] : details,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
