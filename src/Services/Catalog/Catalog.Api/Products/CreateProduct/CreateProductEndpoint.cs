using BuildingBlocks.Auth;

namespace Catalog.Api.Products.CreateProduct;

public record CreateProductRequest(string Name, List<string> Categories, string Description, string ImageFile, decimal Price);

public record CreateProductResponse(Guid Id);

public class CreateProductEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/products", async (CreateProductRequest request, ISender sender) =>
        {
            CreateProductCommand command = new CreateProductCommand(
                request.Name,
                request.Categories,
                request.Description,
                request.ImageFile,
                request.Price);

            CreateProductResult result = await sender.Send(command);

            CreateProductResponse response = new CreateProductResponse(result.Id);

            return Results.Created($"/products/{response.Id}", response);
        })
        .RequireAuthorization(AuthorizationPolicies.AdminOnly)
        .WithName("CreateProduct")
        .Produces<CreateProductResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithSummary("Create a new product")
        .WithDescription("Creates a new product with the provided details and returns the created product's ID.");
    }
}
