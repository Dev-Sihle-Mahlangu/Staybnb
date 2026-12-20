using System.Security.Claims;
using Staybnb.Web.Models;

namespace Staybnb.Web.Helpers;

public static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public static bool IsHostOrAdmin(this ClaimsPrincipal user) =>
        user.IsInRole(RoleNames.Host) || user.IsInRole(RoleNames.Admin) || user.IsInRole(RoleNames.SuperAdmin);
}
