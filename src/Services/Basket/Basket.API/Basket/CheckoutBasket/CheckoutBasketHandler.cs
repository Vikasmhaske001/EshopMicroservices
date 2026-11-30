using BuildingBlocks.Logging;
using BuildingBlocks.Messaging.Events;
using MassTransit;
using Basket.API.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Basket.API.Basket.CheckoutBasket;

public record CheckoutBasketCommand(BasketCheckoutDto BasketCheckoutDto)
    : ICommand<CheckoutBasketResult>;
public record CheckoutBasketResult(bool IsSuccess);

public class CheckoutBasketCommandValidator
    : AbstractValidator<CheckoutBasketCommand>
{
    public CheckoutBasketCommandValidator()
    {
        RuleFor(x => x.BasketCheckoutDto).NotNull().WithMessage("BasketCheckoutDto can't be null");
        RuleFor(x => x.BasketCheckoutDto.UserName).NotEmpty().WithMessage("UserName is required");
    }
}

public class CheckoutBasketCommandHandler
    (IBasketRepository repository, IPublishEndpoint publishEndpoint,
     IHttpContextAccessor httpContextAccessor, ILogger<CheckoutBasketCommandHandler> logger)
    : ICommandHandler<CheckoutBasketCommand, CheckoutBasketResult>
{
    public async Task<CheckoutBasketResult> Handle(CheckoutBasketCommand command, CancellationToken cancellationToken)
    {
        logger.LogInformation("Checkout started for {UserName}", command.BasketCheckoutDto.UserName);

        var basket = await repository.GetBasket(command.BasketCheckoutDto.UserName, cancellationToken);
        if (basket == null)
        {
            return new CheckoutBasketResult(false);
        }
        ValidateBasketForCheckout(basket);

        var isRetryOfPublishedCheckout = basket.CheckoutEventId is not null;
        var checkoutEventId = basket.CheckoutEventId ?? Guid.NewGuid();

        if (!isRetryOfPublishedCheckout)
        {
            
            basket.CheckoutEventId = checkoutEventId;
            await repository.StoreBasket(basket, cancellationToken);
        }

        var eventMessage = command.BasketCheckoutDto.Adapt<BasketCheckoutEvent>();
        eventMessage = eventMessage with { Id = checkoutEventId };
        eventMessage.TotalPrice = basket.TotalPrice;   
        eventMessage.Items = basket.Items
            .Select(item => new BasketCheckoutItem
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                Quantity = item.Quantity,
                Price = item.EffectivePrice
            })
            .ToList();

     
        var correlationId = httpContextAccessor.HttpContext?.GetCorrelationId();

        await publishEndpoint.Publish(eventMessage, context =>
        {
            if (correlationId is not null)
            {
                context.Headers.Set(CorrelationIdMiddleware.HeaderName, correlationId);
            }
        }, cancellationToken);

        logger.LogInformation("Checkout event published {EventId} for {UserName}",
            checkoutEventId, command.BasketCheckoutDto.UserName);

        await repository.DeleteBasket(command.BasketCheckoutDto.UserName, cancellationToken);

        logger.LogInformation("Basket deleted for {UserName}", command.BasketCheckoutDto.UserName);

        return new CheckoutBasketResult(true);
    }

    private static void ValidateBasketForCheckout(ShoppingCart basket)
    {
        if (basket.Items.Count == 0)
        {
            throw new BadRequestException("Basket is empty and cannot be checked out.");
        }

        foreach (var item in basket.Items)
        {
            if (item.ProductId == Guid.Empty)
            {
                throw new BadRequestException("Basket contains an item with an empty ProductId.");
            }

            if (item.Quantity <= 0)
            {
                throw new BadRequestException($"Quantity must be greater than zero for product {item.ProductId}.");
            }

            if (item.Price <= 0)
            {
                throw new BadRequestException($"Price must be greater than zero for product {item.ProductId}.");
            }

            if (item.EffectivePrice <= 0)
            {
                throw new BadRequestException($"Effective price must be greater than zero for product {item.ProductId}.");
            }
        }
    }
}