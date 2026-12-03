namespace Catalog.Api.Products.GetProductByCategory;

public record GetProductByCategoryResponse(IEnumerable<Product> Products);

public class GetProductByCategoryEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/products/category/{category}", async (string category, ISender sender) =>
        {
            GetProductByCategoryQuery query = new GetProductByCategoryQuery(category);

            GetProductByCategoryResult result = await sender.Send(query);

            GetProductByCategoryResponse response = new GetProductByCategoryResponse(result.Products);

            return Results.Ok(response);
        })
        .WithName("GetProductByCategory")
        .Produces<GetProductByCategoryResponse>(StatusCodes.Status200OK)
        .WithSummary("Get Product By Category")
        .WithDescription("Get Product By Category");
    }
}
