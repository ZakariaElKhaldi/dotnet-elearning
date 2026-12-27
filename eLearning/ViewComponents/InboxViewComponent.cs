using System.Security.Claims;
using eLearning.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eLearning.ViewComponents;

public class InboxViewComponent(ApplicationDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var unread = int.TryParse(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            && await db.Notifications.AnyAsync(n => n.UserId == userId && !n.Read);
        return View(unread);
    }
}
