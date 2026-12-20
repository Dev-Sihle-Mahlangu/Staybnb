using System.ComponentModel.DataAnnotations;

namespace Staybnb.Web.Models;

public class GuestDocument
{
    public int Id { get; set; }

    public int GuestCheckInId { get; set; }
    public GuestCheckIn? GuestCheckIn { get; set; }

    [Required, StringLength(100)]
    public string DocumentType { get; set; } = string.Empty;

    /// <summary>Server-generated stored file name (GUID + extension). Files live outside wwwroot.</summary>
    [Required, StringLength(200)]
    public string FileName { get; set; } = string.Empty;

    [StringLength(200)]
    public string? OriginalFileName { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }

    [StringLength(250)]
    public string? ReviewNote { get; set; }
}
