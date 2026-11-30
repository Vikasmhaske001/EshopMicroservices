namespace Basket.API.Models
{
    public class ShoppingCartItem
    {
        public int Quantity { get; set; } = default!;
        public string Color { get; set; } = default!;
        public decimal Price { get; set; } = default!;
        public decimal DiscountAmount { get; set; }
        public decimal EffectivePrice => Price - DiscountAmount;

        public Guid ProductId { get; set; } = default!;
        public string ProductName { get; set; } = default!;

    }
}
