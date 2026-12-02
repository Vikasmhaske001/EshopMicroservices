using Basket.API.Exceptions;

namespace Basket.API.Basket.GetBasket;

public record GetBasketQuery(string UserName) : IQuery<GetBasketResult>;

public record GetBasketResult(ShoppingCart Cart);

public class GetBasketQueryHandler : IQueryHandler<GetBasketQuery, GetBasketResult>
{
    private readonly IBasketRepository _repository;

    public GetBasketQueryHandler(IBasketRepository repository)
    {
        _repository = repository;
    }

    public async Task<GetBasketResult> Handle(GetBasketQuery query, CancellationToken cancellationToken)
    {
        try
        {
            ShoppingCart basket = await _repository.GetBasket(query.UserName, cancellationToken);

            return new GetBasketResult(basket);
        }
        catch (BasketNotFoundException)
        {
            ShoppingCart emptyBasket = new ShoppingCart { UserName = query.UserName };

            return new GetBasketResult(emptyBasket);
        }
    }
}
