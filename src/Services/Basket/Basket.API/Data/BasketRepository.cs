using Basket.API.Exceptions;

namespace Basket.API.Data;

public class BasketRepository : IBasketRepository
{
    private readonly IDocumentSession _session;

    public BasketRepository(IDocumentSession session)
    {
        _session = session;
    }

    public async Task<ShoppingCart> GetBasket(string userName, CancellationToken cancellationToken = default)
    {
        ShoppingCart? basket = await _session.LoadAsync<ShoppingCart>(userName, cancellationToken);

        if (basket == null)
        {
            throw new BasketNotFoundException(userName);
        }

        return basket;
    }

    public async Task StoreBasket(ShoppingCart basket, CancellationToken cancellationToken = default)
    {
        _session.Store(basket);
        await _session.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteBasket(string userName, CancellationToken cancellationToken = default)
    {
        _session.Delete<ShoppingCart>(userName);
        await _session.SaveChangesAsync(cancellationToken);
    }
}
