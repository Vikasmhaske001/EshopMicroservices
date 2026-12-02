using System.Security.Claims;
using BuildingBlocks.Auth;

namespace Basket.API.Basket.GetBasket;

public record GetBasketResponse(ShoppingCart Cart);

public class GetBasketEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/basket", async (ClaimsPrincipal user, ISender sender) =>
        {
            string userName = user.GetUserName();

            GetBasketResult result = await sender.Send(new GetBasketQuery(userName));

            GetBasketResponse response = new GetBasketResponse(result.Cart);

            return Results.Ok(response);
        })
        .RequireAuthorization()
        .WithName("GetBasket")
        .Produces<GetBasketResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithSummary("Get Basket")
        .WithDescription("Get the authenticated user's basket");
    }
}
