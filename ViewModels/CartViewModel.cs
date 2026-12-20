using NovaCircuit.Models;

namespace NovaCircuit.ViewModels;

public class CartViewModel
{
    public Cart Cart { get; set; } = new();

    public decimal Subtotal =>
        Cart.Items.Sum(item => item.LineTotal);

    public decimal DeliveryFee =>
        Cart.Items.Count == 0 || Subtotal >= 10000
            ? 0
            : 350;

    public decimal Total =>
        Subtotal + DeliveryFee;

    public int TotalQuantity =>
        Cart.Items.Sum(item => item.Quantity);
}