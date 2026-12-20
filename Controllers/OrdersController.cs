using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Data;
using NovaCircuit.Models;

namespace NovaCircuit.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _context;

    public OrdersController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("User is not logged in.");

    public async Task<IActionResult> Index()
    {
        var orders = await _context.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.Payment)
            .Where(order => order.UserId == UserId)
            .OrderByDescending(order => order.PlacedAt)
            .ToListAsync();

        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(item => item.Items)
                .ThenInclude(item => item.Product)
            .Include(item => item.Payment)
            .Include(item => item.Address)
            .FirstOrDefaultAsync(item =>
                item.Id == id &&
                (item.UserId == UserId || User.IsInRole("Admin")));

        if (order is null)
        {
            return NotFound();
        }

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var order = await _context.Orders
                .Include(item => item.Items)
                .Include(item => item.Payment)
                .FirstOrDefaultAsync(item =>
                    item.Id == id &&
                    item.UserId == UserId);

            if (order is null)
            {
                return NotFound();
            }

            if (order.Status is not (OrderStatus.Pending or OrderStatus.Confirmed))
            {
                TempData["Error"] =
                    "Only pending or confirmed orders can be cancelled.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var productIds = order.Items
                .Select(item => item.ProductId)
                .ToList();

            var products = await _context.Products
                .Where(product => productIds.Contains(product.Id))
                .ToDictionaryAsync(product => product.Id);

            foreach (var item in order.Items)
            {
                if (products.TryGetValue(item.ProductId, out var product))
                {
                    product.StockQuantity += item.Quantity;
                    product.UpdatedAt = DateTime.UtcNow;
                }
            }

            order.Status = OrderStatus.Cancelled;
            order.CancelledAt = DateTime.UtcNow;
            order.UpdatedAt = DateTime.UtcNow;

            if (order.Payment is not null)
            {
                order.Payment.Status =
                    order.Payment.Status == PaymentStatus.Paid
                        ? PaymentStatus.Refunded
                        : PaymentStatus.Failed;

                order.Payment.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] =
                $"Order {order.OrderNumber} has been cancelled and stock has been restored.";

            return RedirectToAction(nameof(Details), new { id });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}