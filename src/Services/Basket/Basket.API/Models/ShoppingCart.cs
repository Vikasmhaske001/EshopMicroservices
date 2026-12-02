namespace Basket.API.Models;

public class ShoppingCart
{
    public string UserName { get; set; } = string.Empty;
    public List<ShoppingCartItem> Items { get; set; } = new List<ShoppingCartItem>();
    public decimal TotalPrice => Items.Sum(x => x.EffectivePrice * x.Quantity);
    public Guid? CheckoutEventId { get; set; }
}