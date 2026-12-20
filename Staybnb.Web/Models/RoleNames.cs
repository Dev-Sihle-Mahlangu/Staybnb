namespace Staybnb.Web.Models;

public static class RoleNames
{
    public const string Guest = "Guest";
    public const string Host = "Host";
    public const string Admin = "Admin";
    public const string SuperAdmin = "SuperAdmin";
    public const string AdminOrSuperAdmin = "Admin,SuperAdmin";

    public static readonly string[] All = { Guest, Host, Admin, SuperAdmin };
}
