using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Models;

namespace Staybnb.Web.Services;

public interface IHostApplicationService
{
    /// <summary>Approves the application and performs the Guest -> Host role transition.</summary>
    Task<ServiceResult> ApproveAsync(int applicationId, string adminId);
    Task<ServiceResult> RejectAsync(int applicationId, string adminId, string? reason);
}

public class HostApplicationService : IHostApplicationService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IActivityLogService _log;
    private readonly INotificationService _notify;

    public HostApplicationService(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        IActivityLogService log, INotificationService notify)
    {
        _db = db;
        _userManager = userManager;
        _log = log;
        _notify = notify;
    }

    public async Task<ServiceResult> ApproveAsync(int applicationId, string adminId)
    {
        var application = await _db.HostApplications
            .Include(a => a.ApplicationUser).Include(a => a.Property)
            .FirstOrDefaultAsync(a => a.Id == applicationId);
        if (application == null) return ServiceResult.Fail("Application not found.");
        if (application.Status != ApplicationStatus.Pending) return ServiceResult.Fail("This application has already been reviewed.");

        var user = application.ApplicationUser!;
        var roleChanged = false;

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // The transition: add Host, remove Guest (a user is either a Guest or a Host, never both).
        if (!await _userManager.IsInRoleAsync(user, RoleNames.Host))
        {
            var add = await _userManager.AddToRoleAsync(user, RoleNames.Host);
            if (!add.Succeeded) return ServiceResult.Fail("Could not assign the Host role.");
            roleChanged = true;
        }

        if (await _userManager.IsInRoleAsync(user, RoleNames.Guest))
        {
            var remove = await _userManager.RemoveFromRoleAsync(user, RoleNames.Guest);
            if (!remove.Succeeded) return ServiceResult.Fail("Could not remove the Guest role.");
            roleChanged = true;
        }

        application.Status = ApplicationStatus.Approved;
        application.ReviewedById = adminId;
        application.ReviewedAt = DateTime.UtcNow;
        application.RejectionReason = null;
        application.Property!.IsActive = true;

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        await _log.LogAsync(adminId, "HostApplicationApproved", ActivityType.HostApplication,
            $"Application #{application.Id} for user {user.Id}");
        if (roleChanged)
        {
            await _log.LogAsync(adminId, "RoleChangedGuestToHost", ActivityType.RoleChange,
                $"User {user.Id}: removed Guest, added Host");
        }

        await _notify.NotifyAsync(user.Id, "Host Application Approved",
            $"Congratulations! Your host application for '{application.Property.Title}' has been approved and is now live.",
            NotificationType.HostApplication, "/Host/Dashboard");

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectAsync(int applicationId, string adminId, string? reason)
    {
        var application = await _db.HostApplications
            .Include(a => a.Property)
            .FirstOrDefaultAsync(a => a.Id == applicationId);
        if (application == null) return ServiceResult.Fail("Application not found.");
        if (application.Status != ApplicationStatus.Pending) return ServiceResult.Fail("This application has already been reviewed.");

        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (reason is { Length: > 500 }) reason = reason[..500];

        application.Status = ApplicationStatus.Rejected;
        application.ReviewedById = adminId;
        application.ReviewedAt = DateTime.UtcNow;
        application.RejectionReason = reason;
        application.Property!.IsActive = false;
        await _db.SaveChangesAsync();

        await _log.LogAsync(adminId, "HostApplicationRejected", ActivityType.HostApplication,
            $"Application #{application.Id} for user {application.ApplicationUserId}");

        await _notify.NotifyAsync(application.ApplicationUserId, "Host Application Rejected",
            $"Your application for '{application.Property.Title}' was not approved." +
            (reason == null ? string.Empty : $" Reason: {reason}"),
            NotificationType.HostApplication, "/HostApplication/Status");

        return ServiceResult.Ok();
    }
}
