using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Helpers;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.ViewComponents;

/// <summary>Unread notification and message counters shown in the header.</summary>
public class NavCountersViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _db;

    public NavCountersViewComponent(ApplicationDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var model = new NavCountersViewModel();
        if (UserClaimsPrincipal.Identity?.IsAuthenticated == true)
        {
            var me = UserClaimsPrincipal.GetUserId();
            model.UnreadNotifications = await _db.Notifications.CountAsync(n => n.UserId == me && !n.IsRead);
            model.UnreadMessages = await _db.Messages.CountAsync(m => m.ReceiverId == me && !m.IsRead);
        }

        return View(model);
    }
}
