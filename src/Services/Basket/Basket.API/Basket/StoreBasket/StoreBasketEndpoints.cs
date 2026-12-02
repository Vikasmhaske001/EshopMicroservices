using System.Security.Claims;
using BuildingBlocks.Auth;

namespace Basket.API.Basket.StoreBasket;

public record StoreBasketRequest(ShoppingCart Cart);

public record StoreBasketResponse(string UserName);

public class StoreBasketEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/basket", async (StoreBasketRequest request, ClaimsPrincipal user, ISender sender) =>
        {
            if (request.Cart == null)
            {
                throw new BadRequestException("Cart is required.");
            }

            request.Cart.UserName = user.GetUserName();

            StoreBasketCommand command = new StoreBasketCommand(request.Cart);

            StoreBasketResult result = await sender.Send(command);

            StoreBasketResponse response = new StoreBasketResponse(result.UserName);

            return Results.Created("/basket", response);
        })
        .RequireAuthorization()
        .WithName("StoreBasket")
        .Produces<StoreBasketResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithSummary("Store Basket")
        .WithDescription("Create or replace the authenticated user's basket");
    }
}
