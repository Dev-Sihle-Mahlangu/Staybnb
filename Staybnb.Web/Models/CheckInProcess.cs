using System.ComponentModel.DataAnnotations;

namespace Staybnb.Web.Models;

public class CheckInProcess
{
    public int Id { get; set; }

    public int PropertyId { get; set; }
    public HostProperty? Property { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = "Check-in process";

    /// <summary>JSON: { "rules": [...], "requiredDocuments": [...] }. See Services/CheckInProcessSteps.</summary>
    [Required]
    public string StepsJson { get; set; } = "{}";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<GuestCheckIn> GuestCheckIns { get; set; } = new List<GuestCheckIn>();
}
