using System.ComponentModel.DataAnnotations;

namespace Staybnb.Web.Models;

public class Review
{
    public int Id { get; set; }

    public int PropertyId { get; set; }
    public HostProperty? Property { get; set; }

    [Required]
    public string ReviewerId { get; set; } = string.Empty;
    public ApplicationUser? Reviewer { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; } = 5;

    [StringLength(1000)]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
