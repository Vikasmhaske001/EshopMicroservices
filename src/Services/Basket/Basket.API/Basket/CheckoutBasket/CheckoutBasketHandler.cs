using Basket.API.Dtos;
using BuildingBlocks.Logging;
using BuildingBlocks.Messaging.Events;
using MassTransit;

namespace Basket.API.Basket.CheckoutBasket;

public record CheckoutBasketCommand(BasketCheckoutDto BasketCheckoutDto) : ICommand<CheckoutBasketResult>;

public record CheckoutBasketResult(bool IsSuccess);

public class CheckoutBasketCommandValidator : AbstractValidator<CheckoutBasketCommand>
{
    public CheckoutBasketCommandValidator()
    {
        RuleFor(x => x.BasketCheckoutDto).NotNull().WithMessage("BasketCheckoutDto can't be null");
        RuleFor(x => x.BasketCheckoutDto.UserName).NotEmpty().WithMessage("UserName is required");
    }
}

public class CheckoutBasketCommandHandler : ICommandHandler<CheckoutBasketCommand, CheckoutBasketResult>
{
    private readonly IBasketRepository _repository;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<CheckoutBasketCommandHandler> _logger;

    public CheckoutBasketCommandHandler(
        IBasketRepository repository,
        IPublishEndpoint publishEndpoint,
        IHttpContextAccessor httpContextAccessor,
        ILogger<CheckoutBasketCommandHandler> logger)
    {
        _repository = repository;
        _publishEndpoint = publishEndpoint;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task<CheckoutBasketResult> Handle(CheckoutBasketCommand command, CancellationToken cancellationToken)
    {
        BasketCheckoutDto dto = command.BasketCheckoutDto;

        _logger.LogInformation("Checkout started for {UserName}", dto.UserName);

        ShoppingCart basket = await _repository.GetBasket(dto.UserName, cancellationToken);

        ValidateBasket(basket);

        Guid checkoutEventId = await GetOrCreateCheckoutEventId(basket, cancellationToken);

        BasketCheckoutEvent checkoutEvent = BuildEvent(dto, basket, checkoutEventId);

        string? correlationId = _httpContextAccessor.HttpContext?.GetCorrelationId();

        await _publishEndpoint.Publish(checkoutEvent, context =>
        {
            if (correlationId != null)
            {
                context.Headers.Set(CorrelationIdMiddleware.HeaderName, correlationId);
            }
        }, cancellationToken);

        _logger.LogInformation("Checkout event published {EventId} for {UserName}", checkoutEventId, dto.UserName);

        await _repository.DeleteBasket(dto.UserName, cancellationToken);

        _logger.LogInformation("Basket deleted for {UserName}", dto.UserName);

        return new CheckoutBasketResult(true);
    }

    private async Task<Guid> GetOrCreateCheckoutEventId(ShoppingCart basket, CancellationToken cancellationToken)
    {
        if (basket.CheckoutEventId != null)
        {
            return basket.CheckoutEventId.Value;
        }

        Guid newEventId = Guid.NewGuid();

        basket.CheckoutEventId = newEventId;
        await _repository.StoreBasket(basket, cancellationToken);

        return newEventId;
    }

    private static BasketCheckoutEvent BuildEvent(BasketCheckoutDto dto, ShoppingCart basket, Guid checkoutEventId)
    {
        BasketCheckoutEvent checkoutEvent = new BasketCheckoutEvent
        {
            Id = checkoutEventId,
            UserName = dto.UserName,
            CustomerId = dto.CustomerId,
            TotalPrice = basket.TotalPrice,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            EmailAddress = dto.EmailAddress,
            AddressLine = dto.AddressLine,
            Country = dto.Country,
            State = dto.State,
            ZipCode = dto.ZipCode,
            CardName = dto.CardName,
            CardNumber = dto.CardNumber,
            Expiration = dto.Expiration,
            CVV = dto.CVV,
            PaymentMethod = dto.PaymentMethod
        };

        foreach (ShoppingCartItem item in basket.Items)
        {
            BasketCheckoutItem checkoutItem = new BasketCheckoutItem
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                Quantity = item.Quantity,
                Price = item.EffectivePrice
            };

            checkoutEvent.Items.Add(checkoutItem);
        }

        return checkoutEvent;
    }

    private static void ValidateBasket(ShoppingCart basket)
    {
        if (basket.Items.Count == 0)
        {
            throw new BadRequestException("Basket is empty and cannot be checked out.");
        }

        foreach (ShoppingCartItem item in basket.Items)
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
