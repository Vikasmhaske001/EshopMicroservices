using BuildingBlocks.Pagination;

namespace Catalog.Api.Products.GetProducts;

public record GetProductsRequest(
    int PageNumber = 1,
    int PageSize = PaginationDefaults.DefaultPageSize,
    string? Category = null,
    string? Search = null,
    string? SortBy = null,
    string? SortDirection = null);

public record GetProductsResponse(PaginatedResult<Product> Products);

public class GetProductsEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/products", async ([AsParameters] GetProductsRequest request, ISender sender) =>
        {
            GetProductsQuery query = new GetProductsQuery(
                request.PageNumber,
                request.PageSize,
                request.Category,
                request.Search,
                request.SortBy,
                request.SortDirection);

            GetProductsResult result = await sender.Send(query);

            GetProductsResponse response = new GetProductsResponse(result.Products);

            return Results.Ok(response);
        })
        .WithName("GetProducts")
        .Produces<GetProductsResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithSummary("Get Products")
        .WithDescription("Paginated product listing. Supports category/search filters and name/price sorting.");
    }
}
