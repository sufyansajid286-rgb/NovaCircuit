using NovaCircuit.Models;

namespace NovaCircuit.ViewModels;

public class ShopViewModel
{
    public List<Product> Products { get; set; } = new();

    public List<Category> Categories { get; set; } = new();

    public string? Search { get; set; }

    public string? Category { get; set; }

    public string Sort { get; set; } = "featured";

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public bool InStockOnly { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 12;

    public int TotalProducts { get; set; }

    public int TotalPages =>
        TotalProducts == 0
            ? 1
            : (int)Math.Ceiling(TotalProducts / (double)PageSize);
}