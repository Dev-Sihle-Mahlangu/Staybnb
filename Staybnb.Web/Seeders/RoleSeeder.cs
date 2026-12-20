using Microsoft.AspNetCore.Identity;
using Staybnb.Web.Models;

namespace Staybnb.Web.Seeders;

/// <summary>
/// Runs on startup: creates the four roles and the SuperAdmin account.
/// SuperAdmin credentials come from configuration (SeedSuperAdmin:Email / Password),
/// supplied by appsettings.Development.json, user-secrets or environment variables - never hard-coded here.
/// </summary>
public static class RoleSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("RoleSeeder");

        foreach (var role in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var email = config["SeedSuperAdmin:Email"];
        var password = config["SeedSuperAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("SeedSuperAdmin:Email/Password are not configured - no SuperAdmin was created.");
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing != null)
        {
            if (!await userManager.IsInRoleAsync(existing, RoleNames.SuperAdmin))
            {
                await userManager.AddToRoleAsync(existing, RoleNames.SuperAdmin);
            }
            return;
        }

        var superAdmin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = config["SeedSuperAdmin:FirstName"] ?? "Super",
            LastName = config["SeedSuperAdmin:LastName"] ?? "Admin"
        };

        var result = await userManager.CreateAsync(superAdmin, password);
        if (!result.Succeeded)
        {
            logger.LogError("Could not create the SuperAdmin: {Errors}",
                string.Join("; ", result.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(superAdmin, RoleNames.SuperAdmin);
        logger.LogInformation("SuperAdmin account created for {Email}.", email);
    }
}
