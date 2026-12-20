using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Data;
using NovaCircuit.Models;

namespace NovaCircuit.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReviewsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("User is not logged in.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int productId,
        int rating,
        string title,
        string comment)
    {
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.Id == productId &&
                item.IsActive);

        if (product is null)
        {
            return NotFound();
        }

        if (rating < 1 || rating > 5)
        {
            TempData["Error"] = "Please select a rating between 1 and 5 stars.";
            return RedirectToProduct(product.Slug);
        }

        if (string.IsNullOrWhiteSpace(title) ||
            title.Trim().Length < 3 ||
            title.Trim().Length > 100)
        {
            TempData["Error"] = "Review title must be between 3 and 100 characters.";
            return RedirectToProduct(product.Slug);
        }

        if (string.IsNullOrWhiteSpace(comment) ||
            comment.Trim().Length < 10 ||
            comment.Trim().Length > 1000)
        {
            TempData["Error"] = "Review comment must be between 10 and 1000 characters.";
            return RedirectToProduct(product.Slug);
        }

        var alreadyReviewed = await _context.Reviews
            .AnyAsync(review =>
                review.ProductId == productId &&
                review.UserId == UserId);

        if (alreadyReviewed)
        {
            TempData["Error"] = "You have already reviewed this product.";
            return RedirectToProduct(product.Slug);
        }

        var hasDeliveredOrder = await _context.Orders
            .AnyAsync(order =>
                order.UserId == UserId &&
                order.Status == OrderStatus.Delivered &&
                order.Items.Any(item => item.ProductId == productId));

        if (!hasDeliveredOrder)
        {
            TempData["Error"] =
                "You can review this product after your order is delivered.";

            return RedirectToProduct(product.Slug);
        }

        var review = new Review
        {
            ProductId = productId,
            UserId = UserId,
            Rating = rating,
            Title = title.Trim(),
            Comment = comment.Trim(),
            IsApproved = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Thank you. Your review has been submitted and will appear after admin approval.";

        return RedirectToProduct(product.Slug);
    }

    private IActionResult RedirectToProduct(string slug)
    {
        return RedirectToAction(
            "Details",
            "Shop",
            new { slug });
    }
}