using Basket.API.Catalog;
using Discount.Grpc;

namespace Basket.API.Basket.StoreBasket;

public record StoreBasketCommand(ShoppingCart Cart) : ICommand<StoreBasketResult>;

public record StoreBasketResult(string UserName);

public class StoreBasketCommandValidator : AbstractValidator<StoreBasketCommand>
{
    public StoreBasketCommandValidator()
    {
        RuleFor(x => x.Cart).NotNull().WithMessage("Cart can not be null");
        RuleFor(x => x.Cart.UserName).NotEmpty().WithMessage("UserName is required");
        RuleForEach(x => x.Cart.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).NotEmpty().WithMessage("ProductId is required");
            item.RuleFor(i => i.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than zero");
        });
    }
}

/// <summary>
/// Stores the user's basket. The client only decides which products and how many:
/// names and prices come from Catalog.API, discounts from Discount.Grpc.
/// </summary>
public class StoreBasketCommandHandler : ICommandHandler<StoreBasketCommand, StoreBasketResult>
{
    private readonly IBasketRepository _repository;
    private readonly ICatalogClient _catalogClient;
    private readonly DiscountProtoService.DiscountProtoServiceClient _discountClient;

    public StoreBasketCommandHandler(
        IBasketRepository repository,
        ICatalogClient catalogClient,
        DiscountProtoService.DiscountProtoServiceClient discountClient)
    {
        _repository = repository;
        _catalogClient = catalogClient;
        _discountClient = discountClient;
    }

    public async Task<StoreBasketResult> Handle(StoreBasketCommand command, CancellationToken cancellationToken)
    {
        await ApplyCatalogPrices(command.Cart, cancellationToken);

        await ApplyDiscounts(command.Cart, cancellationToken);

        await _repository.StoreBasket(command.Cart, cancellationToken);

        return new StoreBasketResult(command.Cart.UserName);
    }

    /// <summary>
    /// Replaces whatever name and price the client sent with the catalog's values.
    /// </summary>
    private async Task ApplyCatalogPrices(ShoppingCart cart, CancellationToken cancellationToken)
    {
        Dictionary<Guid, CatalogProduct> products = new Dictionary<Guid, CatalogProduct>();

        foreach (Guid productId in cart.Items.Select(i => i.ProductId).Distinct())
        {
            CatalogProduct? product = await _catalogClient.GetProduct(productId, cancellationToken);

            if (product == null)
            {
                throw new BadRequestException($"Product {productId} does not exist in the catalog.");
            }

            products[productId] = product;
        }

        foreach (ShoppingCartItem item in cart.Items)
        {
            CatalogProduct product = products[item.ProductId];
            item.ProductName = product.Name;
            item.Price = product.Price;
        }
    }

    /// <summary>
    /// Looks up each product's discount, clamped to [0, price] so no line goes negative.
    /// </summary>
    private async Task ApplyDiscounts(ShoppingCart cart, CancellationToken cancellationToken)
    {
        foreach (ShoppingCartItem item in cart.Items)
        {
            GetDiscountRequest request = new GetDiscountRequest { ProductName = item.ProductName };

            CouponModel coupon = await _discountClient.GetDiscountAsync(request, cancellationToken: cancellationToken);

            item.DiscountAmount = Math.Clamp((decimal)coupon.Amount, 0m, item.Price);
        }
    }
}
