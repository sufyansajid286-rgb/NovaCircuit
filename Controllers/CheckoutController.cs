using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Data;
using NovaCircuit.Models;
using NovaCircuit.Services;
using NovaCircuit.ViewModels;

namespace NovaCircuit.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NotificationService _notificationService;

    public CheckoutController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        NotificationService notificationService)
    {
        _context = context;
        _userManager = userManager;
        _notificationService = notificationService;
    }

    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("User is not logged in.");

    public async Task<IActionResult> Index(
        int? buyNowProductId = null,
        int buyNowQuantity = 1)
    {
        var model = await BuildCheckoutModelAsync(
            buyNowProductId,
            buyNowQuantity);

        if (model.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty. Add a product before checkout.";
            return RedirectToAction("Index", "Shop");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BuyNow(int productId, int quantity = 1)
    {
        if (quantity < 1)
        {
            quantity = 1;
        }

        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.Id == productId &&
                item.IsActive);

        if (product is null)
        {
            TempData["Error"] = "Product not found.";
            return RedirectToAction("Index", "Shop");
        }

        if (!product.IsInStock || quantity > product.StockQuantity)
        {
            TempData["Error"] =
                $"Only {product.StockQuantity} item(s) of {product.Name} are available.";

            return RedirectToAction(
                "Details",
                "Shop",
                new { slug = product.Slug });
        }

        return RedirectToAction(nameof(Index), new
        {
            buyNowProductId = productId,
            buyNowQuantity = quantity
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
    {
        var checkoutModel = await BuildCheckoutModelAsync(
            model.IsBuyNow ? model.BuyNowProductId : null,
            model.BuyNowQuantity);

        model.Items = checkoutModel.Items;
        model.Addresses = checkoutModel.Addresses;

        if (model.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty. Add a product before checkout.";
            return RedirectToAction("Index", "Shop");
        }

        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var productIds = model.Items
                .Select(item => item.Product.Id)
                .ToList();

            var products = await _context.Products
                .Where(product => productIds.Contains(product.Id))
                .ToDictionaryAsync(product => product.Id);

            foreach (var item in model.Items)
            {
                if (!products.TryGetValue(item.Product.Id, out var product) ||
                    !product.IsActive ||
                    item.Quantity > product.StockQuantity)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"{item.Product.Name} does not have enough stock.");

                    return View("Index", model);
                }
            }

            Address? savedAddress = null;

            if (model.SelectedAddressId.HasValue)
            {
                savedAddress = await _context.Addresses
                    .FirstOrDefaultAsync(address =>
                        address.Id == model.SelectedAddressId.Value &&
                        address.UserId == UserId);
            }

            if (savedAddress is null && model.SaveAddress)
            {
                savedAddress = new Address
                {
                    UserId = UserId,
                    FullName = model.FullName.Trim(),
                    Phone = model.Phone.Trim(),
                    AddressLine1 = model.AddressLine1.Trim(),
                    AddressLine2 = model.AddressLine2,
                    City = model.City.Trim(),
                    Province = model.Province.Trim(),
                    PostalCode = model.PostalCode,
                    Country = "Pakistan",
                    IsDefault = !model.Addresses.Any(),
                    CreatedAt = DateTime.UtcNow
                };

                _context.Addresses.Add(savedAddress);
                await _context.SaveChangesAsync();
            }

            var deliveryAddress = string.Join(
                ", ",
                new[]
                {
                    model.AddressLine1.Trim(),
                    model.AddressLine2,
                    model.City.Trim(),
                    model.Province.Trim(),
                    model.PostalCode,
                    "Pakistan"
                }.Where(part => !string.IsNullOrWhiteSpace(part)));

            var order = new Order
            {
                OrderNumber = $"TMP-{Guid.NewGuid():N}"[..24],
                UserId = UserId,
                AddressId = savedAddress?.Id,
                CustomerName = model.FullName.Trim(),
                Phone = model.Phone.Trim(),
                DeliveryAddress = deliveryAddress,
                City = model.City.Trim(),
                Province = model.Province.Trim(),
                PostalCode = model.PostalCode,
                Subtotal = model.Subtotal,
                DeliveryFee = model.DeliveryFee,
                Discount = 0,
                TotalAmount = model.Total,
                Status = OrderStatus.Pending,
                Notes = model.Notes,
                PlacedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            foreach (var item in model.Items)
            {
                var product = products[item.Product.Id];

                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductSku = product.Sku,
                    ProductName = product.Name,
                    ProductImageUrl = product.ImageUrl,
                    UnitPrice = product.SellingPrice,
                    Quantity = item.Quantity
                });

                product.StockQuantity -= item.Quantity;
                product.UpdatedAt = DateTime.UtcNow;
            }

            order.Payment = new Payment
            {
                Method = PaymentMethod.CashOnDelivery,
                Status = PaymentStatus.Pending,
                Amount = order.TotalAmount,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            order.OrderNumber =
                $"NC-{order.PlacedAt:yyyyMMdd}-{order.Id:D4}";

            if (!model.IsBuyNow)
            {
                var cart = await _context.Carts
                    .Include(item => item.Items)
                    .FirstOrDefaultAsync(item => item.UserId == UserId);

                if (cart is not null)
                {
                    _context.CartItems.RemoveRange(cart.Items);
                    cart.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await _notificationService.NotifyAdminsAsync(
                NotificationType.OrderPlaced,
                "New Order Placed",
                $"Order {order.OrderNumber} was placed by {order.CustomerName}. Total: Rs. {order.TotalAmount:N0}.",
                $"/Orders/Details/{order.Id}");

            await _notificationService.NotifyUserAsync(
                order.UserId,
                NotificationType.OrderPlaced,
                "Order Placed Successfully",
                $"Your order {order.OrderNumber} has been placed. Total payable: Rs. {order.TotalAmount:N0}.",
                $"/Orders/Details/{order.Id}");

            TempData["Success"] =
                $"Order {order.OrderNumber} placed successfully. Pay cash on delivery.";

            return RedirectToAction(
                "Details",
                "Orders",
                new { id = order.Id });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task<CheckoutViewModel> BuildCheckoutModelAsync(
        int? buyNowProductId,
        int buyNowQuantity)
    {
        var user = await _userManager.GetUserAsync(User);

        var addresses = await _context.Addresses
            .AsNoTracking()
            .Where(address => address.UserId == UserId)
            .OrderByDescending(address => address.IsDefault)
            .ThenByDescending(address => address.CreatedAt)
            .ToListAsync();

        var defaultAddress = addresses.FirstOrDefault();

        var model = new CheckoutViewModel
        {
            Addresses = addresses,
            SelectedAddressId = defaultAddress?.Id,
            IsBuyNow = buyNowProductId.HasValue,
            BuyNowProductId = buyNowProductId,
            BuyNowQuantity = Math.Max(buyNowQuantity, 1),
            FullName = defaultAddress?.FullName ?? user?.FullName ?? string.Empty,
            Phone = defaultAddress?.Phone ?? user?.PhoneNumber ?? string.Empty,
            AddressLine1 = defaultAddress?.AddressLine1 ?? string.Empty,
            AddressLine2 = defaultAddress?.AddressLine2,
            City = defaultAddress?.City ?? string.Empty,
            Province = defaultAddress?.Province ?? string.Empty,
            PostalCode = defaultAddress?.PostalCode
        };

        if (buyNowProductId.HasValue)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(item => item.Category)
                .FirstOrDefaultAsync(item =>
                    item.Id == buyNowProductId.Value &&
                    item.IsActive);

            if (product is not null)
            {
                model.Items.Add(new CheckoutItemViewModel
                {
                    Product = product,
                    Quantity = Math.Min(
                        Math.Max(buyNowQuantity, 1),
                        Math.Max(product.StockQuantity, 1)),
                    UnitPrice = product.SellingPrice
                });
            }
        }
        else
        {
            var cart = await _context.Carts
                .AsNoTracking()
                .Include(item => item.Items)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.Category)
                .FirstOrDefaultAsync(item => item.UserId == UserId);

            if (cart is not null)
            {
                model.Items = cart.Items
                    .Where(item => item.Product.IsActive)
                    .Select(item => new CheckoutItemViewModel
                    {
                        Product = item.Product,
                        Quantity = item.Quantity,
                        UnitPrice = item.Product.SellingPrice
                    })
                    .ToList();
            }
        }

        return model;
    }
}