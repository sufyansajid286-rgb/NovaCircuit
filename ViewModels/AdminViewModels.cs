using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using NovaCircuit.Models;

namespace NovaCircuit.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public int TotalCategories { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int DeliveredOrders { get; set; }
    public decimal TotalSales { get; set; }
    public decimal TodaySales { get; set; }

    public List<Order> RecentOrders { get; set; } = new();
    public List<Product> LowStockProducts { get; set; } = new();
    public List<ProductSalesViewModel> TopProducts { get; set; } = new();
    public List<OrderStatusReportViewModel> OrderStatusReport { get; set; } = new();
}

public class ProductSalesViewModel
{
    public string ProductName { get; set; } = string.Empty;
    public int QuantitySold { get; set; }
    public decimal Revenue { get; set; }
}

public class OrderStatusReportViewModel
{
    public OrderStatus Status { get; set; }
    public int OrderCount { get; set; }
    public decimal TotalAmount { get; set; }
}

public class AdminProductViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Sku { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Brand { get; set; }

    [Required]
    [StringLength(250, MinimumLength = 10)]
    [Display(Name = "Short Description")]
    public string ShortDescription { get; set; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 20)]
    public string Description { get; set; } = string.Empty;

    [Range(1, 10000000)]
    public decimal Price { get; set; }

    [Range(1, 10000000)]
    [Display(Name = "Discount Price")]
    public decimal? DiscountPrice { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Stock Quantity")]
    public int StockQuantity { get; set; }

    [StringLength(500)]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Upload Product Image")]
    public IFormFile? ImageFile { get; set; }

    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }

    public List<SelectListItem> Categories { get; set; } = new();
}

public class AdminCategoryViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    [StringLength(500)]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    [Range(0, 1000)]
    [Display(Name = "Display Order")]
    public int DisplayOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public int ProductCount { get; set; }
}

public class AdminCustomerViewModel
{
    public ApplicationUser User { get; set; } = new();
    public int OrderCount { get; set; }
    public decimal TotalSpent { get; set; }
    public DateTime? LastOrderAt { get; set; }
}