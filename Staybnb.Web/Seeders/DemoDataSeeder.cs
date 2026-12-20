using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Models;
using Staybnb.Web.Services;

namespace Staybnb.Web.Seeders;

/// <summary>
/// DEVELOPMENT ONLY (Seed:DemoData = true). Creates demo accounts and listings so the
/// marketplace is not empty on first run. The demo password is a well-known development value.
/// </summary>
public static class DemoDataSeeder
{
    public const string DemoPassword = "Demo@12345!";
    public const string HostEmail = "host.demo@staybnb.test";
    public const string GuestEmail = "guest.demo@staybnb.test";
    public const string AdminEmail = "admin.demo@staybnb.test";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var host = await EnsureUserAsync(userManager, HostEmail, "Elsie", "Masuku", RoleNames.Host);
        await EnsureUserAsync(userManager, GuestEmail, "Banele", "Mthembu", RoleNames.Guest);
        await EnsureUserAsync(userManager, AdminEmail, "Lunga", "Aphane", RoleNames.Admin);

        if (await db.HostProperties.AnyAsync(p => p.HostId == host.Id)) return;

        var amenities = await db.Amenities.ToListAsync();
        List<Amenity> Pick(params string[] names) => amenities.Where(a => names.Contains(a.Name)).ToList();

        var demo = new[]
        {
            ("Lovely City Apartment", "Umhlanga", "Apartment", 1780m, 350m, 4, 2, 2, 2, "/images/demo-1.svg",
                "Modern apartment with sweeping ocean views, steps from the promenade, restaurants and shops.",
                Pick("Wifi", "Kitchen", "Air Conditioning", "TV", "Workspace")),
            ("Cozy Forest Cabin", "Durban", "Cabin", 3100m, 450m, 8, 4, 5, 4, "/images/demo-2.svg",
                "Escape to our cozy forest cabin, tucked away among towering trees and birdsong. Slow mornings on the deck, evenings by the fire.",
                Pick("Wifi", "Kitchen", "Heating", "Braai / BBQ", "Garden")),
            ("Beautiful Beachfront Villa", "Umhlanga", "Villa", 2100m, 500m, 6, 3, 4, 3, "/images/demo-3.svg",
                "Wake up to the sound of waves in this beachfront villa with a private pool and open-plan living.",
                Pick("Wifi", "Pool", "Air Conditioning", "Free Parking", "Braai / BBQ")),
            ("Drakensberg Mountain Retreat", "Drakensberg", "House", 1320m, 300m, 5, 3, 3, 2, "/images/demo-4.svg",
                "A warm stone-and-timber home with mountain views, a fireplace and hiking trails right outside.",
                Pick("Wifi", "Heating", "Kitchen", "Free Parking", "Garden")),
            ("Nelspruit Garden Cottage", "Nelspruit", "Cottage", 950m, 200m, 3, 1, 2, 1, "/images/demo-1.svg",
                "A quiet garden cottage ten minutes from the Kruger gate route, with a shaded patio and breakfast nook.",
                Pick("Wifi", "Kitchen", "Garden", "Free Parking")),
            ("Mpumalanga Holiday Cabin", "Mpumalanga", "Cabin", 1230m, 250m, 4, 2, 3, 1, "/images/demo-2.svg",
                "Wooden cabin on the escarpment with a wrap-around deck and a lovely sunset view.",
                Pick("Wifi", "Heating", "Braai / BBQ", "Kitchen"))
        };

        foreach (var d in demo)
        {
            var property = new HostProperty
            {
                Title = d.Item1,
                City = d.Item2,
                PropertyType = d.Item3,
                PricePerNight = d.Item4,
                CleaningFee = d.Item5,
                MaxGuests = d.Item6,
                Bedrooms = d.Item7,
                Beds = d.Item8,
                Bathrooms = d.Item9,
                Address = $"{Random.Shared.Next(1, 99)} Demo Road, {d.Item2}, South Africa",
                Description = d.Item11,
                HostId = host.Id,
                IsActive = true,
                Images = new List<PropertyImage> { new() { ImageUrl = d.Item10 } },
                Amenities = d.Item12,
                CheckInProcess = new CheckInProcess
                {
                    Title = "Check-in process",
                    StepsJson = CheckInProcessSteps.Default().ToJson()
                }
            };

            db.HostApplications.Add(new HostApplication
            {
                ApplicationUserId = host.Id,
                Property = property,
                Status = ApplicationStatus.Approved,
                ReviewedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager, string email, string first, string last, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user != null) return user;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = first,
            LastName = last
        };

        var result = await userManager.CreateAsync(user, DemoPassword);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Could not create demo user: " +
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        await userManager.AddToRoleAsync(user, role);
        return user;
    }
}
