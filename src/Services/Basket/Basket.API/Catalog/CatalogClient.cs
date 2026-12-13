using System.Net;

namespace Basket.API.Catalog;

/// <summary>
/// Calls Catalog.API's public GET /products/{id} endpoint.
/// </summary>
public class CatalogClient : ICatalogClient
{
    private readonly HttpClient _httpClient;

    public CatalogClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<CatalogProduct?> GetProduct(Guid productId, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync($"/products/{productId}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        GetProductByIdResponse? body = await response.Content.ReadFromJsonAsync<GetProductByIdResponse>(cancellationToken);

        if (body?.Product == null)
        {
            return null;
        }

        return new CatalogProduct(body.Product.Id, body.Product.Name, body.Product.Price);
    }

    private record GetProductByIdResponse(CatalogProductDto? Product);

    private record CatalogProductDto(Guid Id, string Name, decimal Price);
}
