namespace Basket.API.Catalog;

/// <summary>
/// The product data Basket.API trusts: name and price as Catalog.API stores them.
/// </summary>
public record CatalogProduct(Guid Id, string Name, decimal Price);

/// <summary>
/// Looks products up in Catalog.API, the source of truth for names and prices.
/// </summary>
public interface ICatalogClient
{
    /// <summary>
    /// Returns the product, or null when Catalog.API has no product with this id.
    /// </summary>
    Task<CatalogProduct?> GetProduct(Guid productId, CancellationToken cancellationToken = default);
}
