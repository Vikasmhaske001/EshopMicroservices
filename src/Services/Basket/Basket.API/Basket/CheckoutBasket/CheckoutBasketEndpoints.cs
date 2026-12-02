using System.Security.Claims;
using Basket.API.Dtos;
using BuildingBlocks.Auth;

namespace Basket.API.Basket.CheckoutBasket;

public record CheckoutBasketRequest(BasketCheckoutDto BasketCheckoutDto);

public record CheckoutBasketResponse(bool IsSuccess);

public class CheckoutBasketEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/basket/checkout", async (CheckoutBasketRequest request, ClaimsPrincipal user, ISender sender) =>
        {
            if (request.BasketCheckoutDto == null)
            {
                throw new BadRequestException("BasketCheckoutDto is required.");
            }

            request.BasketCheckoutDto.UserName = user.GetUserName();
            request.BasketCheckoutDto.CustomerId = user.GetUserId();

            CheckoutBasketCommand command = new CheckoutBasketCommand(request.BasketCheckoutDto);

            CheckoutBasketResult result = await sender.Send(command);

            CheckoutBasketResponse response = new CheckoutBasketResponse(result.IsSuccess);

            return Results.Ok(response);
        })
        .RequireAuthorization()
        .WithName("CheckoutBasket")
        .Produces<CheckoutBasketResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithSummary("Checkout Basket")
        .WithDescription("Checkout Basket");
    }
}
