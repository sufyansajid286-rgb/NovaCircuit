using System.ComponentModel.DataAnnotations;
using NovaCircuit.Models;

namespace NovaCircuit.ViewModels;

public class CheckoutViewModel
{
    public List<CheckoutItemViewModel> Items { get; set; } = new();

    public List<Address> Addresses { get; set; } = new();

    public int? SelectedAddressId { get; set; }

    public bool IsBuyNow { get; set; }

    public int? BuyNowProductId { get; set; }

    public int BuyNowQuantity { get; set; } = 1;

    [Required]
    [StringLength(100, MinimumLength = 3)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [Display(Name = "Phone Number")]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 5)]
    [Display(Name = "Address")]
    public string AddressLine1 { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Address Line 2")]
    public string? AddressLine2 { get; set; }

    [Required]
    [StringLength(80)]
    public string City { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string Province { get; set; } = string.Empty;

    [StringLength(20)]
    [Display(Name = "Postal Code")]
    public string? PostalCode { get; set; }

    [StringLength(500)]
    [Display(Name = "Order Notes")]
    public string? Notes { get; set; }

    public bool SaveAddress { get; set; } = true;

    public decimal Subtotal =>
        Items.Sum(item => item.LineTotal);

    public decimal DeliveryFee =>
        Items.Count == 0 || Subtotal >= 10000
            ? 0
            : 350;

    public decimal Total =>
        Subtotal + DeliveryFee;

    public int TotalQuantity =>
        Items.Sum(item => item.Quantity);
}

public class CheckoutItemViewModel
{
    public Product Product { get; set; } = new();

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal =>
        UnitPrice * Quantity;
}