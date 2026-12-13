using Basket.API.Basket.StoreBasket;
using Basket.API.Catalog;
using Basket.API.Data;
using Basket.API.Models;
using BuildingBlocks.Exceptions;
using Discount.Grpc;
using Grpc.Core;
using Xunit;

namespace Basket.API.Tests;

public class StoreBasketHandlerTests
{
    private static readonly Guid IPhoneId = Guid.Parse("5334c996-8457-4cf0-815c-ed2b77c4ff61");
    private static readonly Guid CheapId = Guid.Parse("c67d6323-e8b1-4bdf-9a75-b0d0d2e7e914");

    private readonly FakeRepository _repository = new FakeRepository();
    private readonly FakeCatalog _catalog = new FakeCatalog();
    private readonly FakeDiscountClient _discounts = new FakeDiscountClient();

    public StoreBasketHandlerTests()
    {
        _catalog.Products[IPhoneId] = new CatalogProduct(IPhoneId, "IPhone X", 79999m);
        _catalog.Products[CheapId] = new CatalogProduct(CheapId, "Cheap Cable", 300m);
    }

    private StoreBasketCommandHandler CreateHandler() =>
        new StoreBasketCommandHandler(_repository, _catalog, _discounts);

    private static ShoppingCart Cart(params ShoppingCartItem[] items) =>
        new ShoppingCart { UserName = "piyush", Items = items.ToList() };

    [Fact]
    public async Task Client_price_and_name_are_replaced_with_catalog_values()
    {
        ShoppingCart cart = Cart(new ShoppingCartItem
        {
            ProductId = IPhoneId, ProductName = "Totally an iPhone", Quantity = 2, Price = 100m
        });

        await CreateHandler().Handle(new StoreBasketCommand(cart), CancellationToken.None);

        ShoppingCartItem stored = Assert.Single(_repository.Stored!.Items);
        Assert.Equal(79999m, stored.Price);
        Assert.Equal("IPhone X", stored.ProductName);
        Assert.Equal(2, stored.Quantity);
    }

    [Fact]
    public async Task Discount_is_looked_up_by_catalog_name_and_applied()
    {
        _discounts.Amounts["IPhone X"] = 5000;
        ShoppingCart cart = Cart(new ShoppingCartItem { ProductId = IPhoneId, ProductName = "x", Quantity = 1, Price = 100m });

        await CreateHandler().Handle(new StoreBasketCommand(cart), CancellationToken.None);

        ShoppingCartItem stored = _repository.Stored!.Items[0];
        Assert.Equal(5000m, stored.DiscountAmount);
        Assert.Equal(74999m, stored.EffectivePrice);
        Assert.Equal(74999m, _repository.Stored.TotalPrice);
    }

    [Fact]
    public async Task Discount_larger_than_price_is_clamped_to_price()
    {
        _discounts.Amounts["Cheap Cable"] = 5000;
        ShoppingCart cart = Cart(new ShoppingCartItem { ProductId = CheapId, Quantity = 3 });

        await CreateHandler().Handle(new StoreBasketCommand(cart), CancellationToken.None);

        ShoppingCartItem stored = _repository.Stored!.Items[0];
        Assert.Equal(300m, stored.DiscountAmount);
        Assert.Equal(0m, stored.EffectivePrice);
        Assert.Equal(0m, _repository.Stored.TotalPrice);
    }

    [Fact]
    public async Task Negative_discount_is_clamped_to_zero()
    {
        _discounts.Amounts["Cheap Cable"] = -50;
        ShoppingCart cart = Cart(new ShoppingCartItem { ProductId = CheapId, Quantity = 1 });

        await CreateHandler().Handle(new StoreBasketCommand(cart), CancellationToken.None);

        Assert.Equal(0m, _repository.Stored!.Items[0].DiscountAmount);
        Assert.Equal(300m, _repository.Stored.Items[0].EffectivePrice);
    }

    [Fact]
    public async Task Unknown_product_is_rejected_and_nothing_is_stored()
    {
        ShoppingCart cart = Cart(new ShoppingCartItem { ProductId = Guid.NewGuid(), Quantity = 1, Price = 1m });

        await Assert.ThrowsAsync<BadRequestException>(
            () => CreateHandler().Handle(new StoreBasketCommand(cart), CancellationToken.None));

        Assert.Null(_repository.Stored);
    }

    [Fact]
    public async Task Same_product_twice_is_looked_up_once()
    {
        ShoppingCart cart = Cart(
            new ShoppingCartItem { ProductId = IPhoneId, Quantity = 1 },
            new ShoppingCartItem { ProductId = IPhoneId, Quantity = 1 });

        await CreateHandler().Handle(new StoreBasketCommand(cart), CancellationToken.None);

        Assert.Equal(1, _catalog.Lookups);
        Assert.All(_repository.Stored!.Items, i => Assert.Equal(79999m, i.Price));
    }

    [Fact]
    public void Effective_price_of_an_old_stored_basket_never_goes_negative()
    {
        ShoppingCartItem item = new ShoppingCartItem { Price = 100m, DiscountAmount = 5000m, Quantity = 1 };

        Assert.Equal(0m, item.EffectivePrice);
    }

    [Fact]
    public void Validator_rejects_empty_product_id_and_non_positive_quantity()
    {
        StoreBasketCommandValidator validator = new StoreBasketCommandValidator();
        ShoppingCart cart = Cart(
            new ShoppingCartItem { ProductId = Guid.Empty, Quantity = 1 },
            new ShoppingCartItem { ProductId = IPhoneId, Quantity = 0 });

        FluentValidation.Results.ValidationResult result = validator.Validate(new StoreBasketCommand(cart));

        Assert.Equal(2, result.Errors.Count);
    }

    private sealed class FakeRepository : IBasketRepository
    {
        public ShoppingCart? Stored { get; private set; }

        public Task<ShoppingCart> GetBasket(string userName, CancellationToken cancellationToken = default) =>
            Task.FromResult(Stored ?? new ShoppingCart { UserName = userName });

        public Task StoreBasket(ShoppingCart basket, CancellationToken cancellationToken = default)
        {
            Stored = basket;
            return Task.CompletedTask;
        }

        public Task DeleteBasket(string userName, CancellationToken cancellationToken = default)
        {
            Stored = null;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCatalog : ICatalogClient
    {
        public Dictionary<Guid, CatalogProduct> Products { get; } = new Dictionary<Guid, CatalogProduct>();
        public int Lookups { get; private set; }

        public Task<CatalogProduct?> GetProduct(Guid productId, CancellationToken cancellationToken = default)
        {
            Lookups++;
            Products.TryGetValue(productId, out CatalogProduct? product);
            return Task.FromResult(product);
        }
    }

    private sealed class FakeDiscountClient : DiscountProtoService.DiscountProtoServiceClient
    {
        public Dictionary<string, int> Amounts { get; } = new Dictionary<string, int>();

        public override AsyncUnaryCall<CouponModel> GetDiscountAsync(GetDiscountRequest request, CallOptions options)
        {
            Amounts.TryGetValue(request.ProductName, out int amount);
            CouponModel coupon = new CouponModel { ProductName = request.ProductName, Amount = amount };

            return new AsyncUnaryCall<CouponModel>(
                Task.FromResult(coupon),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { });
        }
    }
}
