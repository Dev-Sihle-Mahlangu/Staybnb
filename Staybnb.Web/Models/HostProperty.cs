using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Staybnb.Web.Models;

public class HostProperty
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "1", "1000000")]
    public decimal PricePerNight { get; set; }

    [Required]
    public string HostId { get; set; } = string.Empty;

    [ForeignKey(nameof(HostId))]
    public ApplicationUser? Host { get; set; }

    [Required, StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string PropertyType { get; set; } = "Apartment";

    [Range(1, 50)]
    public int MaxGuests { get; set; } = 2;

    [Range(0, 50)]
    public int Bedrooms { get; set; } = 1;

    [Range(1, 50)]
    public int Beds { get; set; } = 1;

    [Range(0, 50)]
    public int Bathrooms { get; set; } = 1;

    [Range(typeof(decimal), "0", "100000")]
    public decimal CleaningFee { get; set; }

    /// <summary>Only active (and approved) properties appear in public discovery.</summary>
    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PropertyImage> Images { get; set; } = new List<PropertyImage>();
    public ICollection<Amenity> Amenities { get; set; } = new List<Amenity>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public CheckInProcess? CheckInProcess { get; set; }
    public HostApplication? Application { get; set; }
}
