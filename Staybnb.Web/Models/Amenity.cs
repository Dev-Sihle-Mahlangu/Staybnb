using System.ComponentModel.DataAnnotations;

namespace Staybnb.Web.Models;

public class Amenity
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [StringLength(50)]
    public string IconClass { get; set; } = "bi-check2-circle";

    public ICollection<HostProperty> Properties { get; set; } = new List<HostProperty>();
}
