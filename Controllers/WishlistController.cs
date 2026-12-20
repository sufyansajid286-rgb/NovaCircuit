using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Data;
using NovaCircuit.Models;

namespace NovaCircuit.Controllers;

[Authorize]
public class WishlistController : Controller
{
    private readonly ApplicationDbContext _context;

    public WishlistController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("User is not logged in.");

    public async Task<IActionResult> Index()
    {
        var items = await _context.WishlistItems
            .AsNoTracking()
            .Include(item => item.Product)
                .ThenInclude(product => product.Category)
            .Where(item =>
                item.UserId == UserId &&
                item.Product.IsActive)
            .OrderByDescending(item => item.AddedAt)
            .ToListAsync();

        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(item =>
                item.Id == productId &&
                item.IsActive);

        if (product is null)
        {
            TempData["Error"] = "Product not found.";
            return RedirectToAction("Index", "Shop");
        }

        var alreadyExists = await _context.WishlistItems
            .AnyAsync(item =>
                item.UserId == UserId &&
                item.ProductId == productId);

        if (alreadyExists)
        {
            TempData["Success"] = $"{product.Name} is already in your wishlist.";
            return RedirectToAction(nameof(Index));
        }

        _context.WishlistItems.Add(new WishlistItem
        {
            UserId = UserId,
            ProductId = product.Id,
            AddedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        TempData["Success"] = $"{product.Name} added to wishlist.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int wishlistItemId)
    {
        var item = await _context.WishlistItems
            .FirstOrDefaultAsync(wishlistItem =>
                wishlistItem.Id == wishlistItemId &&
                wishlistItem.UserId == UserId);

        if (item is not null)
        {
            _context.WishlistItems.Remove(item);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Item removed from wishlist.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveToCart(int wishlistItemId)
    {
        var wishlistItem = await _context.WishlistItems
            .Include(item => item.Product)
            .FirstOrDefaultAsync(item =>
                item.Id == wishlistItemId &&
                item.UserId == UserId);

        if (wishlistItem is null)
        {
            TempData["Error"] = "Wishlist item not found.";
            return RedirectToAction(nameof(Index));
        }

        var product = wishlistItem.Product;

        if (!product.IsActive || !product.IsInStock)
        {
            TempData["Error"] = $"{product.Name} is currently unavailable.";
            return RedirectToAction(nameof(Index));
        }

        var cart = await _context.Carts
            .Include(item => item.Items)
            .FirstOrDefaultAsync(item => item.UserId == UserId);

        if (cart is null)
        {
            cart = new Cart
            {
                UserId = UserId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Carts.Add(cart);
            await _context.SaveChangesAsync();
        }

        var cartItem = cart.Items
            .FirstOrDefault(item => item.ProductId == product.Id);

        var requestedQuantity = (cartItem?.Quantity ?? 0) + 1;

        if (requestedQuantity > product.StockQuantity)
        {
            TempData["Error"] =
                $"Only {product.StockQuantity} item(s) of {product.Name} are available.";

            return RedirectToAction(nameof(Index));
        }

        if (cartItem is null)
        {
            cart.Items.Add(new CartItem
            {
                ProductId = product.Id,
                Quantity = 1,
                UnitPrice = product.SellingPrice,
                AddedAt = DateTime.UtcNow
            });
        }
        else
        {
            cartItem.Quantity = requestedQuantity;
            cartItem.UnitPrice = product.SellingPrice;
        }

        cart.UpdatedAt = DateTime.UtcNow;

        _context.WishlistItems.Remove(wishlistItem);

        await _context.SaveChangesAsync();

        TempData["Success"] = $"{product.Name} moved to cart.";

        return RedirectToAction("Index", "Cart");
    }
}