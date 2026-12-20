using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Staybnb.Web.Helpers;
using Staybnb.Web.Models;
using Staybnb.Web.Services;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Controllers;

// Guest-only multi-step check-in for approved bookings.
[Authorize(Roles = RoleNames.Guest)]
public class CheckInController : Controller
{
    private readonly ICheckInService _checkIn;

    public CheckInController(ICheckInService checkIn) => _checkIn = checkIn;

    // GET /CheckIn/Index/{id}?step=n   (id = booking id)
    [HttpGet]
    public async Task<IActionResult> Index(int id, int? step)
    {
        var model = await _checkIn.GetWizardAsync(id, User.GetUserId(), step);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> AcceptRules(int id, bool accepted)
    {
        if (!accepted)
        {
            TempData["Error"] = "Please tick the box to confirm you accept the house rules.";
            return RedirectToAction(nameof(Index), new { id, step = 1 });
        }

        var result = await _checkIn.AcceptRulesAsync(id, User.GetUserId());
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index), new { id });
        }

        return RedirectToAction(nameof(Index), new { id, step = 2 });
    }

    [HttpPost]
    public async Task<IActionResult> SaveArrival(CheckInArrivalViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { id = model.BookingId, step = 2 });
        }

        var result = await _checkIn.SaveArrivalAsync(User.GetUserId(), model);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index), new { id = model.BookingId });
        }

        return RedirectToAction(nameof(Index), new { id = model.BookingId, step = 3 });
    }

    [HttpPost]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadDocument(int id, string documentType, IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please choose a file to upload.";
            return RedirectToAction(nameof(Index), new { id, step = 3 });
        }

        var result = await _checkIn.UploadDocumentAsync(id, User.GetUserId(), documentType, file);
        if (result.Succeeded) TempData["Success"] = $"{documentType} uploaded. The host will verify it after you submit.";
        else TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index), new { id, step = 3 });
    }

    [HttpPost]
    public async Task<IActionResult> Submit(int id)
    {
        var result = await _checkIn.SubmitAsync(id, User.GetUserId());
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index), new { id, step = 3 });
        }

        TempData["Success"] = "Check-in submitted. Your host will verify your documents.";
        return RedirectToAction("Details", "Bookings", new { id });
    }
}
