using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Staybnb.Web.Models;
using Staybnb.Web.Services;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IActivityLogService _log;
    private readonly INotificationService _notify;
    private readonly ILogger<AccountController> _logger;

    public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
        IActivityLogService log, INotificationService notify, ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _log = log;
        _notify = notify;
        _logger = logger;
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new RegisterViewModel());
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        // Only the fields on the ViewModel are bound, so a visitor cannot choose a role or other protected fields.
        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim()
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        // Every new registrant is a Guest.
        await _userManager.AddToRoleAsync(user, RoleNames.Guest);

        await _log.LogAsync(user.Id, "UserRegistered", ActivityType.Registration, "Registered with the Guest role");
        await _notify.NotifyAsync(user.Id, "Welcome to Staybnb",
            "Your account is ready. Browse stays or apply to become a Host.", NotificationType.General, "/");

        await _signInManager.SignInAsync(user, isPersistent: false);
        await _log.LogAsync(user.Id, "UserLoggedIn", ActivityType.Login, "Signed in after registration");

        TempData["Success"] = "Welcome to Staybnb! Your account has been created.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            await _log.LogAsync(user.Id, "UserLoggedIn", ActivityType.Login, "Successful login");
            return RedirectAfterLogin(model.ReturnUrl, await _userManager.GetRolesAsync(user));
        }

        if (result.IsLockedOut)
        {
            await _log.LogAsync(user.Id, "AccountLockedOut", ActivityType.Login, "Too many failed login attempts");
            ModelState.AddModelError(string.Empty, "Too many failed attempts. Your account is locked for a few minutes.");
        }
        else
        {
            await _log.LogAsync(user.Id, "LoginFailed", ActivityType.Login, "Incorrect password");
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
        }

        return View(model);
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Logout()
    {
        var userId = _userManager.GetUserId(User);
        await _signInManager.SignOutAsync();
        if (userId != null) await _log.LogAsync(userId, "UserLoggedOut", ActivityType.Logout);
        _logger.LogInformation("User {UserId} logged out.", userId);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectAfterLogin(string? returnUrl, IList<string> roles)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        if (roles.Contains(RoleNames.SuperAdmin) || roles.Contains(RoleNames.Admin)) return RedirectToAction("Dashboard", "Admin");
        if (roles.Contains(RoleNames.Host)) return RedirectToAction("Dashboard", "Host");
        return RedirectToAction("Index", "Home");
    }
}
