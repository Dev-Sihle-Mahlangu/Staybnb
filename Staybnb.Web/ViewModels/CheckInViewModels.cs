using System.ComponentModel.DataAnnotations;
using Staybnb.Web.Models;

namespace Staybnb.Web.ViewModels;

public class CheckInConfigViewModel
{
    public int PropertyId { get; set; }
    public string PropertyTitle { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Title { get; set; } = "Check-in process";

    [Display(Name = "House rules (one per line)")]
    [StringLength(3000)]
    public string Rules { get; set; } = string.Empty;

    [Display(Name = "Required documents (one per line)")]
    [StringLength(1000)]
    public string RequiredDocuments { get; set; } = string.Empty;
}

public class CheckInWizardViewModel
{
    public Booking Booking { get; set; } = null!;
    public GuestCheckIn CheckIn { get; set; } = null!;
    public string PropertyTitle { get; set; } = string.Empty;
    public string CheckInTitle { get; set; } = string.Empty;
    public List<string> Rules { get; set; } = new();
    public List<string> RequiredDocuments { get; set; } = new();
    public int Step { get; set; } = 1;
    public bool ReadOnly { get; set; }

    public bool AllDocumentsUploaded =>
        RequiredDocuments.All(r => CheckIn.Documents.Any(d => d.DocumentType == r));
}

public class CheckInArrivalViewModel
{
    public int BookingId { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Expected arrival time")]
    public string ArrivalTime { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    [Display(Name = "Contact phone")]
    public string ContactPhone { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Notes for the host (optional)")]
    public string? Notes { get; set; }
}
