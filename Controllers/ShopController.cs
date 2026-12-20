using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Data;
using NovaCircuit.Models;
using NovaCircuit.ViewModels;

namespace NovaCircuit.Controllers;

public class ShopController : Controller
{
    private readonly ApplicationDbContext _context;

    public ShopController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? category,
        string sort = "featured",
        decimal? minPrice = null,
        decimal? maxPrice = null,
        bool inStockOnly = false,
        int page = 1)
    {
        const int pageSize = 12;

        var query = _context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Where(product => product.IsActive && product.Category.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();

            query = query.Where(product =>
                product.Name.Contains(keyword) ||
                product.Sku.Contains(keyword) ||
                (product.Brand != null && product.Brand.Contains(keyword)) ||
                product.Category.Name.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(product =>
                product.Category.Slug == category);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(product =>
                (product.DiscountPrice ?? product.Price) >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(product =>
                (product.DiscountPrice ?? product.Price) <= maxPrice.Value);
        }

        if (inStockOnly)
        {
            query = query.Where(product => product.StockQuantity > 0);
        }

        query = sort switch
        {
            "price-low" => query
                .OrderBy(product => product.DiscountPrice ?? product.Price),

            "price-high" => query
                .OrderByDescending(product => product.DiscountPrice ?? product.Price),

            "name" => query
                .OrderBy(product => product.Name),

            "newest" => query
                .OrderByDescending(product => product.CreatedAt),

            _ => query
                .OrderByDescending(product => product.IsFeatured)
                .ThenByDescending(product => product.CreatedAt)
        };

        var totalProducts = await query.CountAsync();
        var totalPages = totalProducts == 0
            ? 1
            : (int)Math.Ceiling(totalProducts / (double)pageSize);

        page = Math.Clamp(page, 1, totalPages);

        var products = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var categories = await _context.Categories
            .AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.DisplayOrder)
            .ToListAsync();

        var model = new ShopViewModel
        {
            Products = products,
            Categories = categories,
            Search = search,
            Category = category,
            Sort = sort,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            InStockOnly = inStockOnly,
            Page = page,
            PageSize = pageSize,
            TotalProducts = totalProducts
        };

        return View(model);
    }

    public async Task<IActionResult> Details(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return NotFound();
        }

        var product = await _context.Products
            .AsNoTracking()
            .Include(item => item.Category)
            .FirstOrDefaultAsync(item =>
                item.Slug == slug &&
                item.IsActive &&
                item.Category.IsActive);

        if (product is null)
        {
            return NotFound();
        }

        var reviews = await _context.Reviews
            .AsNoTracking()
            .Include(review => review.User)
            .Where(review =>
                review.ProductId == product.Id &&
                review.IsApproved)
            .OrderByDescending(review => review.CreatedAt)
            .ToListAsync();

        var relatedProducts = await _context.Products
            .AsNoTracking()
            .Include(item => item.Category)
            .Where(item =>
                item.CategoryId == product.CategoryId &&
                item.Id != product.Id &&
                item.IsActive)
            .OrderByDescending(item => item.IsFeatured)
            .ThenByDescending(item => item.CreatedAt)
            .Take(4)
            .ToListAsync();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var canReview = false;
        var hasReviewed = false;

        if (!string.IsNullOrWhiteSpace(userId))
        {
            hasReviewed = await _context.Reviews
                .AsNoTracking()
                .AnyAsync(review =>
                    review.ProductId == product.Id &&
                    review.UserId == userId);

            canReview = !hasReviewed && await _context.Orders
                .AsNoTracking()
                .AnyAsync(order =>
                    order.UserId == userId &&
                    order.Status == OrderStatus.Delivered &&
                    order.Items.Any(item => item.ProductId == product.Id));
        }

        var model = new ProductDetailsViewModel
        {
            Product = product,
            RelatedProducts = relatedProducts,
            Reviews = reviews,
            CanReview = canReview,
            HasReviewed = hasReviewed
        };

        return View(model);
    }
}