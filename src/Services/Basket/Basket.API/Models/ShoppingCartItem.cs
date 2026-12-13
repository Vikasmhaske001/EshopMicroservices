namespace Basket.API.Models;

public class ShoppingCartItem
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal DiscountAmount { get; set; }
    // Never below zero, even for a basket stored before discounts were clamped.
    public decimal EffectivePrice => Math.Max(0m, Price - DiscountAmount);
}
