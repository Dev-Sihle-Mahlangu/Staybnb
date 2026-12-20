using System.ComponentModel.DataAnnotations;

namespace Staybnb.Web.Models;

public class PropertyImage
{
    public int Id { get; set; }

    public int PropertyId { get; set; }
    public HostProperty? Property { get; set; }

    [Required, StringLength(300)]
    public string ImageUrl { get; set; } = string.Empty;
}
