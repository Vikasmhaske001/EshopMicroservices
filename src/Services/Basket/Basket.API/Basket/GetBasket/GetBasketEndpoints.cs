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
            var result = await sender.Send(new GetBasketQuery(user.GetUserName()));

            var respose = result.Adapt<GetBasketResponse>();

            return Results.Ok(respose);
        })
        .RequireAuthorization()
        .WithName("GetBasket")
        .Produces<GetBasketResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithSummary("Get Basket")
        .WithDescription("Get the authenticated user's basket");
    }
}
