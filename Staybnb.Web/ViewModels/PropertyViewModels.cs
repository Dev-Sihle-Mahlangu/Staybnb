using System.ComponentModel.DataAnnotations;
using Staybnb.Web.Models;

namespace Staybnb.Web.ViewModels;

public class PropertyCardViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string PropertyType { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public string? ImageUrl { get; set; }
    public int ImageCount { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public bool IsWishlisted { get; set; }
}

public class HomeIndexViewModel
{
    public List<PropertyCardViewModel> Properties { get; set; } = new();
    public List<string> Cities { get; set; } = new();
    public string? City { get; set; }
    public string? PropertyType { get; set; }
}

public class BookingRequestViewModel
{
    public int PropertyId { get; set; }

    [DataType(DataType.Date)]
    public DateTime CheckInDate { get; set; } = DateTime.Today.AddDays(1);

    [DataType(DataType.Date)]
    public DateTime CheckOutDate { get; set; } = DateTime.Today.AddDays(2);

    [Range(1, 50, ErrorMessage = "Enter between 1 and 50 guests.")]
    public int GuestCount { get; set; } = 1;
}

public class PropertyDetailsViewModel
{
    public HostProperty Property { get; set; } = null!;
    public string HostId { get; set; } = string.Empty;
    public string HostName { get; set; } = string.Empty;
    public List<string> ImageUrls { get; set; } = new();
    public List<Amenity> Amenities { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public bool IsWishlisted { get; set; }
    public bool CanReview { get; set; }
    public bool CanBook { get; set; }
    public BookingRequestViewModel Booking { get; set; } = new();
}

public class PropertyFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 20, ErrorMessage = "Describe the property in at least 20 characters.")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Price per night (R)")]
    [Range(typeof(decimal), "1", "1000000", ErrorMessage = "Enter a price between 1 and 1,000,000.")]
    public decimal PricePerNight { get; set; }

    [Display(Name = "Cleaning fee (R)")]
    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Enter a cleaning fee between 0 and 100,000.")]
    public decimal CleaningFee { get; set; }

    [Required, StringLength(250)]
    [Display(Name = "Street address")]
    public string Address { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "Property type")]
    public string PropertyType { get; set; } = "Apartment";

    [Range(1, 50)]
    [Display(Name = "Max guests")]
    public int MaxGuests { get; set; } = 2;

    [Range(0, 50)]
    public int Bedrooms { get; set; } = 1;

    [Range(1, 50)]
    public int Beds { get; set; } = 1;

    [Range(0, 50)]
    public int Bathrooms { get; set; } = 1;

    public List<int> SelectedAmenityIds { get; set; } = new();

    /// <summary>New images. At least one valid image is required when applying.</summary>
    public List<IFormFile> Images { get; set; } = new();

    // Edit-only
    public List<int> RemoveImageIds { get; set; } = new();

    // Display-only (never bound from the request)
    public List<Amenity> AvailableAmenities { get; set; } = new();
    public List<PropertyImage> ExistingImages { get; set; } = new();
}
