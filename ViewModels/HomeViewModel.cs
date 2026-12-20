using NovaCircuit.Models;

namespace NovaCircuit.ViewModels;

public class HomeViewModel
{
    public List<Category> Categories { get; set; } = new();

    public List<Product> FeaturedProducts { get; set; } = new();

    public List<Product> LatestProducts { get; set; } = new();
}