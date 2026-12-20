using NovaCircuit.Models;

namespace NovaCircuit.ViewModels;

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = new();

    public List<Product> RelatedProducts { get; set; } = new();

    public List<Review> Reviews { get; set; } = new();

    public double AverageRating =>
        Reviews.Count == 0
            ? 0
            : Reviews.Average(review => review.Rating);

    public bool CanReview { get; set; }

    public bool HasReviewed { get; set; }
}