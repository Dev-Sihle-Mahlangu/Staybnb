using System.ComponentModel.DataAnnotations;

namespace Staybnb.Web.Models;

public class ActivityLog
{
    public int Id { get; set; }

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [Required, StringLength(100)]
    public string Action { get; set; } = string.Empty;

    public ActivityType ActivityType { get; set; }

    /// <summary>Short non-sensitive context (ids, statuses). Never passwords, tokens or document contents.</summary>
    [StringLength(500)]
    public string? Details { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
