using Staybnb.Web.Models;

namespace Staybnb.Web.ViewModels;

public class GuestDashboardViewModel
{
    public string Name { get; set; } = string.Empty;
    public int TotalBookings { get; set; }
    public int PendingBookings { get; set; }
    public int UpcomingStays { get; set; }
    public int WishlistCount { get; set; }
    public bool HasPendingApplication { get; set; }
    public List<Booking> Upcoming { get; set; } = new();
}

public class HostDashboardViewModel
{
    public string Name { get; set; } = string.Empty;
    public int TotalProperties { get; set; }
    public int ActiveProperties { get; set; }
    public int TotalBookings { get; set; }
    public int PendingRequests { get; set; }
    public int AwaitingVerification { get; set; }
    public decimal TotalEarnings { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public List<Booking> RecentBookings { get; set; } = new();
}

public class AdminDashboardViewModel
{
    public string Name { get; set; } = string.Empty;
    public bool IsSuperAdmin { get; set; }
    public int TotalUsers { get; set; }
    public int PendingApplications { get; set; }
    public int ActiveProperties { get; set; }
    public decimal PlatformRevenue { get; set; }
    public int TotalBookings { get; set; }
    public int PendingBookings { get; set; }
    public int ApprovedHosts { get; set; }
    public List<ActivityLog> RecentActivity { get; set; } = new();
    public List<HostApplication> RecentApplications { get; set; } = new();
    public List<Booking> RecentBookings { get; set; } = new();
}

public class ActivityLogsViewModel
{
    public List<ActivityLog> Logs { get; set; } = new();
    public ActivityType? Type { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}

public class UserRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<string> Roles { get; set; } = new();
    public bool CanPromote => Roles.Contains(RoleNames.Guest) && !Roles.Contains(RoleNames.Admin)
                              && !Roles.Contains(RoleNames.SuperAdmin) && !Roles.Contains(RoleNames.Host);
}

public class UserManagementViewModel
{
    public List<UserRowViewModel> Users { get; set; } = new();
    public string? Search { get; set; }
    public string? Role { get; set; }
}
