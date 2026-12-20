using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Data;
using NovaCircuit.Models;
using NovaCircuit.ViewModels;

namespace NovaCircuit.Controllers;

[Authorize]
public class CartController : Controller
{
    private readonly ApplicationDbContext _context;

    public CartController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("User is not logged in.");

    public async Task<IActionResult> Index()
    {
        var cart = await GetOrCreateCartAsync();

        var model = new CartViewModel
        {
            Cart = cart
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        if (quantity < 1)
        {
            quantity = 1;
        }

        var product = await _context.Products
            .FirstOrDefaultAsync(item =>
                item.Id == productId &&
                item.IsActive);

        if (product is null)
        {
            TempData["Error"] = "Product not found.";
            return RedirectToAction("Index", "Shop");
        }

        if (!product.IsInStock)
        {
            TempData["Error"] = $"{product.Name} is out of stock.";
            return RedirectToAction("Details", "Shop", new { slug = product.Slug });
        }

        var cart = await GetOrCreateCartAsync();

        var existingItem = cart.Items
            .FirstOrDefault(item => item.ProductId == productId);

        var requestedQuantity = quantity + (existingItem?.Quantity ?? 0);

        if (requestedQuantity > product.StockQuantity)
        {
            TempData["Error"] =
                $"Only {product.StockQuantity} item(s) of {product.Name} are available.";

            return RedirectToAction(nameof(Index));
        }

        if (existingItem is null)
        {
            cart.Items.Add(new CartItem
            {
                ProductId = product.Id,
                Quantity = quantity,
                UnitPrice = product.SellingPrice,
                AddedAt = DateTime.UtcNow
            });
        }
        else
        {
            existingItem.Quantity = requestedQuantity;
            existingItem.UnitPrice = product.SellingPrice;
        }

        cart.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] = $"{product.Name} added to cart.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int cartItemId, int quantity)
    {
        var cart = await GetOrCreateCartAsync();

        var item = cart.Items
            .FirstOrDefault(cartItem => cartItem.Id == cartItemId);

        if (item is null)
        {
            TempData["Error"] = "Cart item not found.";
            return RedirectToAction(nameof(Index));
        }

        if (quantity < 1)
        {
            _context.CartItems.Remove(item);
            TempData["Success"] = "Item removed from cart.";
        }
        else if (quantity > item.Product.StockQuantity)
        {
            TempData["Error"] =
                $"Only {item.Product.StockQuantity} item(s) are available.";
            return RedirectToAction(nameof(Index));
        }
        else
        {
            item.Quantity = quantity;
            item.UnitPrice = item.Product.SellingPrice;
            TempData["Success"] = "Cart updated.";
        }

        cart.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        var cart = await GetOrCreateCartAsync();

        var item = cart.Items
            .FirstOrDefault(cartItem => cartItem.Id == cartItemId);

        if (item is not null)
        {
            _context.CartItems.Remove(item);
            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Item removed from cart.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        var cart = await GetOrCreateCartAsync();

        _context.CartItems.RemoveRange(cart.Items);
        cart.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Cart cleared.";

        return RedirectToAction(nameof(Index));
    }

    private async Task<Cart> GetOrCreateCartAsync()
    {
        var cart = await _context.Carts
            .Include(item => item.Items)
                .ThenInclude(item => item.Product)
                    .ThenInclude(product => product.Category)
            .FirstOrDefaultAsync(item => item.UserId == UserId);

        if (cart is not null)
        {
            return cart;
        }

        cart = new Cart
        {
            UserId = UserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Carts.Add(cart);
        await _context.SaveChangesAsync();

        return cart;
    }
}