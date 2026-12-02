using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace Basket.API.Data;

public class CachedBasketRepository : IBasketRepository
{
    private readonly IBasketRepository _repository;
    private readonly IDistributedCache _cache;
    private readonly DistributedCacheEntryOptions _cacheOptions;

    public CachedBasketRepository(
        IBasketRepository repository,
        IDistributedCache cache,
        IConfiguration configuration)
    {
        _repository = repository;
        _cache = cache;

        int minutes = configuration.GetValue<int>("BasketSettings:ExpirationMinutes", 30);

        _cacheOptions = new DistributedCacheEntryOptions
        {
            SlidingExpiration = TimeSpan.FromMinutes(minutes)
        };
    }

    public async Task<ShoppingCart> GetBasket(string userName, CancellationToken cancellationToken = default)
    {
        string? cachedJson = await _cache.GetStringAsync(userName, cancellationToken);

        if (!string.IsNullOrEmpty(cachedJson))
        {
            ShoppingCart? cachedBasket = JsonSerializer.Deserialize<ShoppingCart>(cachedJson);

            if (cachedBasket != null)
            {
                return cachedBasket;
            }
        }

        ShoppingCart basket = await _repository.GetBasket(userName, cancellationToken);

        await SaveToCache(basket, cancellationToken);

        return basket;
    }

    public async Task StoreBasket(ShoppingCart basket, CancellationToken cancellationToken = default)
    {
        await _repository.StoreBasket(basket, cancellationToken);

        await SaveToCache(basket, cancellationToken);
    }

    public async Task DeleteBasket(string userName, CancellationToken cancellationToken = default)
    {
        await _repository.DeleteBasket(userName, cancellationToken);

        await _cache.RemoveAsync(userName, cancellationToken);
    }

    private async Task SaveToCache(ShoppingCart basket, CancellationToken cancellationToken)
    {
        string json = JsonSerializer.Serialize(basket);

        await _cache.SetStringAsync(basket.UserName, json, _cacheOptions, cancellationToken);
    }
}
