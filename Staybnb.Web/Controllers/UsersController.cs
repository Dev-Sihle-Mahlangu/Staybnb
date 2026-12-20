using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.Services;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

// SuperAdmin-only user management: the only place a user can be promoted to Admin.
[Authorize(Roles = RoleNames.SuperAdmin)]
public class UsersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IActivityLogService _log;
    private readonly INotificationService _notify;

    public UsersController(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        IActivityLogService log, INotificationService notify)
    {
        _db = db;
        _userManager = userManager;
        _log = log;
        _notify = notify;
    }

    public async Task<IActionResult> Index(string? search, string? role = RoleNames.Guest)
    {
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u => EF.Functions.Like(u.Email!, "%" + term + "%")
                || EF.Functions.Like(u.FirstName, "%" + term + "%")
                || EF.Functions.Like(u.LastName, "%" + term + "%"));
        }

        if (!string.IsNullOrWhiteSpace(role) && RoleNames.All.Contains(role))
        {
            var roleId = await _db.Roles.Where(r => r.Name == role).Select(r => r.Id).FirstOrDefaultAsync();
            query = query.Where(u => _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }

        var users = await query.OrderBy(u => u.LastName).ThenBy(u => u.FirstName).Take(100).ToListAsync();
        var ids = users.Select(u => u.Id).ToList();

        var roles = await (from ur in _db.UserRoles
                           join r in _db.Roles on ur.RoleId equals r.Id
                           where ids.Contains(ur.UserId)
                           select new { ur.UserId, RoleName = r.Name }).ToListAsync();

        var model = new UserManagementViewModel
        {
            Search = search,
            Role = role,
            Users = users.Select(u => new UserRowViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                CreatedAt = u.CreatedAt,
                Roles = roles.Where(r => r.UserId == u.Id && r.RoleName != null).Select(r => r.RoleName!).OrderBy(r => r).ToList()
            }).ToList()
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> PromoteToAdmin(string id, string? search, string? role)
    {
        // Defence in depth: the controller is SuperAdmin-only, but the rule is enforced here too.
        if (!User.IsInRole(RoleNames.SuperAdmin)) return Forbid();

        var actorId = User.GetUserId();
        var target = await _userManager.FindByIdAsync(id);
        if (target == null) return NotFound();

        if (target.Id == actorId)
        {
            TempData["Error"] = "You cannot change your own role.";
            return RedirectToAction(nameof(Index), new { search, role });
        }

        // Eligible = an existing Guest. Hosts, Admins and SuperAdmins cannot be promoted here.
        if (!await _userManager.IsInRoleAsync(target, RoleNames.Guest))
        {
            TempData["Error"] = "Only Guest accounts can be promoted to Admin.";
            return RedirectToAction(nameof(Index), new { search, role });
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var add = await _userManager.AddToRoleAsync(target, RoleNames.Admin);
        if (!add.Succeeded)
        {
            TempData["Error"] = "Could not assign the Admin role.";
            return RedirectToAction(nameof(Index), new { search, role });
        }

        // An Admin manages the marketplace; they are no longer a Guest.
        await _userManager.RemoveFromRoleAsync(target, RoleNames.Guest);
        await transaction.CommitAsync();

        await _log.LogAsync(actorId, "RolePromotedToAdmin", ActivityType.RoleChange,
            $"User {target.Id}: removed Guest, added Admin");
        await _notify.NotifyAsync(target.Id, "You are now an Admin",
            "A SuperAdmin promoted your account to Admin.", NotificationType.RoleChange, "/Admin/Dashboard");

        TempData["Success"] = $"{target.FullName} is now an Admin.";
        return RedirectToAction(nameof(Index), new { search, role });
    }
}
