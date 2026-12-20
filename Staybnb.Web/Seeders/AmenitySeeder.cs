using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Models;

namespace Staybnb.Web.Seeders;

/// <summary>Seeds the amenity lookup table (idempotent).</summary>
public static class AmenitySeeder
{
    public static readonly (string Name, string Icon)[] Defaults =
    {
        ("Wifi", "bi-wifi"),
        ("Kitchen", "bi-cup-hot"),
        ("Washer", "bi-water"),
        ("Dryer", "bi-wind"),
        ("Air Conditioning", "bi-snow"),
        ("Heating", "bi-thermometer-half"),
        ("Free Parking", "bi-car-front"),
        ("Pool", "bi-droplet"),
        ("Braai / BBQ", "bi-fire"),
        ("TV", "bi-tv"),
        ("Workspace", "bi-laptop"),
        ("Garden", "bi-tree")
    };

    public static async Task SeedAsync(ApplicationDbContext db)
    {
        var existing = await db.Amenities.Select(a => a.Name).ToListAsync();
        foreach (var (name, icon) in Defaults)
        {
            if (!existing.Contains(name))
            {
                db.Amenities.Add(new Amenity { Name = name, IconClass = icon });
            }
        }

        await db.SaveChangesAsync();
    }
}
