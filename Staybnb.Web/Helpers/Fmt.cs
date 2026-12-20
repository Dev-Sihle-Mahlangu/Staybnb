using System.Globalization;
using Staybnb.Web.Models;

namespace Staybnb.Web.Helpers;

/// <summary>Small formatting helpers used by Razor views.</summary>
public static class Fmt
{
    public static string Money(decimal value) =>
        "R " + value.ToString("N2", CultureInfo.InvariantCulture);

    public static string Date(DateTime value) =>
        value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

    public static string DateTimeLocal(DateTime utc) =>
        utc.ToLocalTime().ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture);

    public static string Input(DateTime value) =>
        value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string TimeAgo(DateTime utc)
    {
        var span = DateTime.UtcNow - utc;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
        if (span.TotalDays < 7) return $"{(int)span.TotalDays}d ago";
        return utc.ToLocalTime().ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
    }

    public static string BookingBadge(BookingStatus s) => s switch
    {
        BookingStatus.Pending => "text-bg-warning",
        BookingStatus.Approved => "text-bg-success",
        BookingStatus.CheckedIn => "text-bg-primary",
        BookingStatus.Completed => "text-bg-secondary",
        _ => "text-bg-danger"
    };

    public static string ApplicationBadge(ApplicationStatus s) => s switch
    {
        ApplicationStatus.Pending => "text-bg-warning",
        ApplicationStatus.Approved => "text-bg-success",
        _ => "text-bg-danger"
    };

    public static string CheckInBadge(CheckInStatus s) => s switch
    {
        CheckInStatus.NotStarted => "text-bg-secondary",
        CheckInStatus.InProgress => "text-bg-info",
        CheckInStatus.AwaitingVerification => "text-bg-warning",
        CheckInStatus.Verified => "text-bg-success",
        CheckInStatus.ActionRequired => "text-bg-danger",
        _ => "text-bg-primary"
    };

    public static string DocumentBadge(DocumentStatus s) => s switch
    {
        DocumentStatus.Pending => "text-bg-warning",
        DocumentStatus.Verified => "text-bg-success",
        _ => "text-bg-danger"
    };

    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1
            ? parts[0][..1].ToUpperInvariant()
            : (parts[0][..1] + parts[^1][..1]).ToUpperInvariant();
    }
}
