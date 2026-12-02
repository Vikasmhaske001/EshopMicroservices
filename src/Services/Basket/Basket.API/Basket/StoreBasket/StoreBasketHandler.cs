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
    }
}

public class StoreBasketCommandHandler : ICommandHandler<StoreBasketCommand, StoreBasketResult>
{
    private readonly IBasketRepository _repository;
    private readonly DiscountProtoService.DiscountProtoServiceClient _discountClient;

    public StoreBasketCommandHandler(
        IBasketRepository repository,
        DiscountProtoService.DiscountProtoServiceClient discountClient)
    {
        _repository = repository;
        _discountClient = discountClient;
    }

    public async Task<StoreBasketResult> Handle(StoreBasketCommand command, CancellationToken cancellationToken)
    {
        await ApplyDiscounts(command.Cart, cancellationToken);

        await _repository.StoreBasket(command.Cart, cancellationToken);

        return new StoreBasketResult(command.Cart.UserName);
    }

    private async Task ApplyDiscounts(ShoppingCart cart, CancellationToken cancellationToken)
    {
        foreach (ShoppingCartItem item in cart.Items)
        {
            GetDiscountRequest request = new GetDiscountRequest { ProductName = item.ProductName };

            CouponModel coupon = await _discountClient.GetDiscountAsync(request, cancellationToken: cancellationToken);

            item.DiscountAmount = coupon.Amount;
        }
    }
}
