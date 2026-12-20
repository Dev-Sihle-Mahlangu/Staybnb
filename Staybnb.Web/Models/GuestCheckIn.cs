using System.ComponentModel.DataAnnotations;

namespace Staybnb.Web.Models;

public class GuestCheckIn
{
    public int Id { get; set; }

    public int BookingId { get; set; }
    public Booking? Booking { get; set; }

    public int CheckInProcessId { get; set; }
    public CheckInProcess? CheckInProcess { get; set; }

    public CheckInStatus Status { get; set; } = CheckInStatus.NotStarted;

    /// <summary>Wizard progress: 1 = rules, 2 = arrival details, 3 = documents, 4 = review and submit.</summary>
    public int CurrentStep { get; set; } = 1;

    public DateTime? RulesAcceptedAt { get; set; }

    [StringLength(20)]
    public string? ArrivalTime { get; set; }

    [StringLength(30)]
    public string? ContactPhone { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<GuestDocument> Documents { get; set; } = new List<GuestDocument>();
}
