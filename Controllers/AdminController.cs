using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Data;
using NovaCircuit.Models;
using NovaCircuit.Services;
using NovaCircuit.ViewModels;

namespace NovaCircuit.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;

    private readonly NotificationService _notificationService;

    public AdminController(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    IWebHostEnvironment environment,
    NotificationService notificationService)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
        _notificationService = notificationService;
    }

    public async Task<IActionResult> Index()
    {
        var today = DateTime.UtcNow.Date;

        var model = new AdminDashboardViewModel
        {
            TotalCustomers = await _context.Users.CountAsync(),
            TotalProducts = await _context.Products.CountAsync(),
            TotalCategories = await _context.Categories.CountAsync(),
            TotalOrders = await _context.Orders.CountAsync(),
            PendingOrders = await _context.Orders.CountAsync(
                order => order.Status == OrderStatus.Pending),
            DeliveredOrders = await _context.Orders.CountAsync(
                order => order.Status == OrderStatus.Delivered),
            TotalSales = await _context.Orders
                .Where(order => order.Status != OrderStatus.Cancelled)
                .SumAsync(order => (decimal?)order.TotalAmount) ?? 0,
            TodaySales = await _context.Orders
                .Where(order =>
                    order.Status != OrderStatus.Cancelled &&
                    order.PlacedAt >= today)
                .SumAsync(order => (decimal?)order.TotalAmount) ?? 0,
            RecentOrders = await _context.Orders
                .AsNoTracking()
                .Include(order => order.Items)
                .OrderByDescending(order => order.PlacedAt)
                .Take(8)
                .ToListAsync(),
            LowStockProducts = await _context.Products
                .AsNoTracking()
                .Include(product => product.Category)
                .Where(product => product.StockQuantity <= 5)
                .OrderBy(product => product.StockQuantity)
                .Take(8)
                .ToListAsync(),
            TopProducts = await _context.OrderItems
                .AsNoTracking()
                .Where(item => item.Order.Status != OrderStatus.Cancelled)
                .GroupBy(item => item.ProductName)
                .Select(group => new ProductSalesViewModel
                {
                    ProductName = group.Key,
                    QuantitySold = group.Sum(item => item.Quantity),
                    Revenue = group.Sum(item => item.UnitPrice * item.Quantity)
                })
                .OrderByDescending(item => item.QuantitySold)
                .Take(8)
                .ToListAsync(),
            OrderStatusReport = await _context.Orders
                .AsNoTracking()
                .GroupBy(order => order.Status)
                .Select(group => new OrderStatusReportViewModel
                {
                    Status = group.Key,
                    OrderCount = group.Count(),
                    TotalAmount = group.Sum(order => order.TotalAmount)
                })
                .ToListAsync()
        };

        return View(model);
    }

    public async Task<IActionResult> Products(string? search = null)
    {
        var query = _context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(product =>
                product.Name.Contains(search) ||
                product.Sku.Contains(search) ||
                (product.Brand != null && product.Brand.Contains(search)) ||
                product.Category.Name.Contains(search));
        }

        ViewData["Search"] = search;

        var products = await query
            .OrderByDescending(product => product.CreatedAt)
            .ToListAsync();

        return View(products);
    }

    public async Task<IActionResult> CreateProduct()
    {
        var model = new AdminProductViewModel
        {
            Categories = await GetCategoryOptionsAsync()
        };

        return View("ProductForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(AdminProductViewModel model)
    {
        await ValidateProductAsync(model);

        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategoryOptionsAsync(model.CategoryId);
            return View("ProductForm", model);
        }

        var product = new Product
        {
            Sku = model.Sku.Trim().ToUpperInvariant(),
            Name = model.Name.Trim(),
            Slug = await CreateUniqueProductSlugAsync(model.Name),
            Brand = model.Brand,
            ShortDescription = model.ShortDescription.Trim(),
            Description = model.Description.Trim(),
            Price = model.Price,
            DiscountPrice = model.DiscountPrice,
            StockQuantity = model.StockQuantity,
            ImageUrl = await SaveProductImageAsync(model) ?? model.ImageUrl,
            CategoryId = model.CategoryId,
            IsActive = model.IsActive,
            IsFeatured = model.IsFeatured,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Product {product.Name} created successfully.";
        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> EditProduct(int id)
    {
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);

        if (product is null)
        {
            return NotFound();
        }

        var model = new AdminProductViewModel
        {
            Id = product.Id,
            Sku = product.Sku,
            Name = product.Name,
            Brand = product.Brand,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            Price = product.Price,
            DiscountPrice = product.DiscountPrice,
            StockQuantity = product.StockQuantity,
            ImageUrl = product.ImageUrl,
            CategoryId = product.CategoryId,
            IsActive = product.IsActive,
            IsFeatured = product.IsFeatured,
            Categories = await GetCategoryOptionsAsync(product.CategoryId)
        };

        return View("ProductForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(AdminProductViewModel model)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(item => item.Id == model.Id);

        if (product is null)
        {
            return NotFound();
        }

        await ValidateProductAsync(model);

        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategoryOptionsAsync(model.CategoryId);
            return View("ProductForm", model);
        }

        product.Sku = model.Sku.Trim().ToUpperInvariant();
        product.Name = model.Name.Trim();
        product.Brand = model.Brand;
        product.ShortDescription = model.ShortDescription.Trim();
        product.Description = model.Description.Trim();
        product.Price = model.Price;
        product.DiscountPrice = model.DiscountPrice;
        product.StockQuantity = model.StockQuantity;
        product.ImageUrl = await SaveProductImageAsync(model) ?? model.ImageUrl;
        product.CategoryId = model.CategoryId;
        product.IsActive = model.IsActive;
        product.IsFeatured = model.IsFeatured;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] = $"Product {product.Name} updated successfully.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(item => item.Id == id);

        if (product is null)
        {
            return NotFound();
        }

        var hasOrders = await _context.OrderItems
            .AnyAsync(item => item.ProductId == id);

        if (hasOrders)
        {
            product.IsActive = false;
            product.UpdatedAt = DateTime.UtcNow;

            TempData["Success"] =
                $"{product.Name} has order history, so it was deactivated instead of deleted.";
        }
        else
        {
            _context.Products.Remove(product);
            TempData["Success"] = $"Product {product.Name} deleted successfully.";
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> Categories()
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .Include(category => category.Products)
            .OrderBy(category => category.DisplayOrder)
            .ThenBy(category => category.Name)
            .Select(category => new AdminCategoryViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                ImageUrl = category.ImageUrl,
                DisplayOrder = category.DisplayOrder,
                IsActive = category.IsActive,
                ProductCount = category.Products.Count
            })
            .ToListAsync();

        return View(categories);
    }

    public IActionResult CreateCategory()
    {
        return View("CategoryForm", new AdminCategoryViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCategory(AdminCategoryViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("CategoryForm", model);
        }

        var category = new Category
        {
            Name = model.Name.Trim(),
            Slug = await CreateUniqueCategorySlugAsync(model.Name),
            Description = model.Description,
            ImageUrl = model.ImageUrl,
            DisplayOrder = model.DisplayOrder,
            IsActive = model.IsActive
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Category {category.Name} created successfully.";
        return RedirectToAction(nameof(Categories));
    }

    public async Task<IActionResult> EditCategory(int id)
    {
        var category = await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);

        if (category is null)
        {
            return NotFound();
        }

        var model = new AdminCategoryViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            ImageUrl = category.ImageUrl,
            DisplayOrder = category.DisplayOrder,
            IsActive = category.IsActive
        };

        return View("CategoryForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(AdminCategoryViewModel model)
    {
        var category = await _context.Categories
            .FirstOrDefaultAsync(item => item.Id == model.Id);

        if (category is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View("CategoryForm", model);
        }

        category.Name = model.Name.Trim();
        category.Description = model.Description;
        category.ImageUrl = model.ImageUrl;
        category.DisplayOrder = model.DisplayOrder;
        category.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        TempData["Success"] = $"Category {category.Name} updated successfully.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _context.Categories
            .Include(item => item.Products)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (category is null)
        {
            return NotFound();
        }

        if (category.Products.Count > 0)
        {
            TempData["Error"] =
                "This category has products. Move or delete those products first.";

            return RedirectToAction(nameof(Categories));
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Category {category.Name} deleted successfully.";
        return RedirectToAction(nameof(Categories));
    }

    public async Task<IActionResult> Orders(OrderStatus? status = null)
    {
        var query = _context.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.Payment)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(order => order.Status == status.Value);
        }

        ViewData["Status"] = status;

        var orders = await query
            .OrderByDescending(order => order.PlacedAt)
            .ToListAsync();

        return View(orders);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int id, OrderStatus status)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var order = await _context.Orders
                .Include(item => item.Items)
                .Include(item => item.Payment)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (order is null)
            {
                return NotFound();
            }

            if (order.Status == OrderStatus.Cancelled &&
                status != OrderStatus.Cancelled)
            {
                TempData["Error"] = "A cancelled order cannot be reopened.";
                return RedirectToAction(nameof(Orders));
            }

            if (status == OrderStatus.Cancelled &&
                order.Status != OrderStatus.Cancelled)
            {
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

                order.CancelledAt = DateTime.UtcNow;

                if (order.Payment is not null)
                {
                    order.Payment.Status =
                        order.Payment.Status == PaymentStatus.Paid
                            ? PaymentStatus.Refunded
                            : PaymentStatus.Failed;

                    order.Payment.UpdatedAt = DateTime.UtcNow;
                }
            }

            order.Status = status;
            order.UpdatedAt = DateTime.UtcNow;

            if (status == OrderStatus.Delivered)
            {
                order.DeliveredAt = DateTime.UtcNow;

                if (order.Payment is not null)
                {
                    order.Payment.Status = PaymentStatus.Paid;
                    order.Payment.PaidAt = DateTime.UtcNow;
                    order.Payment.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            await _notificationService.NotifyUserAsync(
    order.UserId,
    status == OrderStatus.Cancelled
        ? NotificationType.OrderCancelled
        : NotificationType.OrderStatusChanged,
    "Order Status Updated",
    $"Your order {order.OrderNumber} status is now {status}.",
    $"/Orders/Details/{order.Id}");

            TempData["Success"] =
                $"Order {order.OrderNumber} status updated to {status}.";

            return RedirectToAction(nameof(Orders));
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<IActionResult> Customers()
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderByDescending(user => user.CreatedAt)
            .ToListAsync();

        var customers = new List<AdminCustomerViewModel>();

        foreach (var user in users)
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .Where(order => order.UserId == user.Id)
                .ToListAsync();

            customers.Add(new AdminCustomerViewModel
            {
                User = user,
                OrderCount = orders.Count,
                TotalSpent = orders
                    .Where(order => order.Status != OrderStatus.Cancelled)
                    .Sum(order => order.TotalAmount),
                LastOrderAt = orders
                    .OrderByDescending(order => order.PlacedAt)
                    .Select(order => (DateTime?)order.PlacedAt)
                    .FirstOrDefault()
            });
        }

        return View(customers);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCustomerLock(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
        {
            return NotFound();
        }

        if (await _userManager.IsInRoleAsync(user, "Admin"))
        {
            TempData["Error"] = "Admin accounts cannot be locked from here.";
            return RedirectToAction(nameof(Customers));
        }

        var isLocked =
            user.LockoutEnd.HasValue &&
            user.LockoutEnd.Value > DateTimeOffset.UtcNow;

        await _userManager.SetLockoutEndDateAsync(
            user,
            isLocked ? null : DateTimeOffset.UtcNow.AddYears(100));

        TempData["Success"] = isLocked
            ? $"{user.FullName} has been unlocked."
            : $"{user.FullName} has been locked.";

        return RedirectToAction(nameof(Customers));
    }

    public async Task<IActionResult> Reviews()
    {
        var reviews = await _context.Reviews
            .AsNoTracking()
            .Include(review => review.Product)
            .Include(review => review.User)
            .OrderBy(review => review.IsApproved)
            .ThenByDescending(review => review.CreatedAt)
            .ToListAsync();

        return View(reviews);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveReview(int id)
    {
        var review = await _context.Reviews
            .FirstOrDefaultAsync(item => item.Id == id);

        if (review is null)
        {
            return NotFound();
        }

        review.IsApproved = true;
        review.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var productName = await _context.Products
    .Where(product => product.Id == review.ProductId)
    .Select(product => product.Name)
    .FirstOrDefaultAsync() ?? "your product";

        await _notificationService.NotifyUserAsync(
            review.UserId,
            NotificationType.ReviewApproved,
            "Review Approved",
            $"Your review for {productName} has been approved and is now visible.",
            "/Notifications");

        TempData["Success"] = "Review approved successfully.";
        return RedirectToAction(nameof(Reviews));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var review = await _context.Reviews
            .FirstOrDefaultAsync(item => item.Id == id);

        if (review is null)
        {
            return NotFound();
        }

        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Review deleted successfully.";
        return RedirectToAction(nameof(Reviews));
    }

    public async Task<IActionResult> Reports()
    {
        var model = new AdminDashboardViewModel
        {
            TotalOrders = await _context.Orders.CountAsync(),
            TotalSales = await _context.Orders
                .Where(order => order.Status != OrderStatus.Cancelled)
                .SumAsync(order => (decimal?)order.TotalAmount) ?? 0,
            TopProducts = await _context.OrderItems
                .AsNoTracking()
                .Where(item => item.Order.Status != OrderStatus.Cancelled)
                .GroupBy(item => item.ProductName)
                .Select(group => new ProductSalesViewModel
                {
                    ProductName = group.Key,
                    QuantitySold = group.Sum(item => item.Quantity),
                    Revenue = group.Sum(item => item.UnitPrice * item.Quantity)
                })
                .OrderByDescending(item => item.Revenue)
                .ToListAsync(),
            OrderStatusReport = await _context.Orders
                .AsNoTracking()
                .GroupBy(order => order.Status)
                .Select(group => new OrderStatusReportViewModel
                {
                    Status = group.Key,
                    OrderCount = group.Count(),
                    TotalAmount = group.Sum(order => order.TotalAmount)
                })
                .ToListAsync()
        };

        return View(model);
    }

    private async Task<List<SelectListItem>> GetCategoryOptionsAsync(
        int? selectedCategoryId = null)
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(category => category.DisplayOrder)
            .ThenBy(category => category.Name)
            .Select(category => new SelectListItem
            {
                Value = category.Id.ToString(),
                Text = category.Name,
                Selected = selectedCategoryId == category.Id
            })
            .ToListAsync();
    }

    private async Task ValidateProductAsync(AdminProductViewModel model)
    {
        if (model.DiscountPrice.HasValue &&
            model.DiscountPrice.Value >= model.Price)
        {
            ModelState.AddModelError(
                nameof(model.DiscountPrice),
                "Discount price must be lower than the regular price.");
        }

        var sku = model.Sku.Trim().ToUpperInvariant();

        var skuExists = await _context.Products.AnyAsync(product =>
            product.Sku == sku &&
            product.Id != model.Id);

        if (skuExists)
        {
            ModelState.AddModelError(
                nameof(model.Sku),
                "This SKU is already used by another product.");
        }

        var categoryExists = await _context.Categories
            .AnyAsync(category => category.Id == model.CategoryId);

        if (!categoryExists)
        {
            ModelState.AddModelError(
                nameof(model.CategoryId),
                "Please select a valid category.");
        }
    }

    private async Task<string?> SaveProductImageAsync(AdminProductViewModel model)
    {
        if (model.ImageFile is null || model.ImageFile.Length == 0)
        {
            return null;
        }

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(model.ImageFile.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            ModelState.AddModelError(
                nameof(model.ImageFile),
                "Only JPG, PNG, and WEBP images are allowed.");

            return null;
        }

        if (model.ImageFile.Length > 5 * 1024 * 1024)
        {
            ModelState.AddModelError(
                nameof(model.ImageFile),
                "Product image must be 5 MB or smaller.");

            return null;
        }

        var folder = Path.Combine(
            _environment.WebRootPath,
            "images",
            "products");

        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await model.ImageFile.CopyToAsync(stream);

        return $"/images/products/{fileName}";
    }

    private async Task<string> CreateUniqueProductSlugAsync(string name)
    {
        var baseSlug = CreateSlug(name);
        var slug = baseSlug;
        var counter = 2;

        while (await _context.Products.AnyAsync(product => product.Slug == slug))
        {
            slug = $"{baseSlug}-{counter}";
            counter++;
        }

        return slug;
    }

    private async Task<string> CreateUniqueCategorySlugAsync(string name)
    {
        var baseSlug = CreateSlug(name);
        var slug = baseSlug;
        var counter = 2;

        while (await _context.Categories.AnyAsync(category => category.Slug == slug))
        {
            slug = $"{baseSlug}-{counter}";
            counter++;
        }

        return slug;
    }

    private static string CreateSlug(string value)
    {
        var slug = value.Trim().ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9]+", "-");
        slug = Regex.Replace(slug, @"-+", "-").Trim('-');

        return string.IsNullOrWhiteSpace(slug)
            ? Guid.NewGuid().ToString("N")[..8]
            : slug;
    }
}