using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Data;

namespace NovaCircuit.ViewComponents;

public class NavbarCountsViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _context;

    public NavbarCountsViewComponent(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal
            .FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return View(new NavbarCountsViewModel());
        }

        var cartCount = await _context.CartItems
            .Where(item => item.Cart.UserId == userId)
            .SumAsync(item => (int?)item.Quantity) ?? 0;

        var wishlistCount = await _context.WishlistItems
            .CountAsync(item => item.UserId == userId);

        var notificationCount = await _context.Notifications
            .CountAsync(notification =>
                notification.UserId == userId &&
                !notification.IsRead);

        var model = new NavbarCountsViewModel
        {
            CartCount = cartCount,
            WishlistCount = wishlistCount,
            NotificationCount = notificationCount
        };

        return View(model);
    }
}

public class NavbarCountsViewModel
{
    public int CartCount { get; set; }
    public int WishlistCount { get; set; }
    public int NotificationCount { get; set; }
}