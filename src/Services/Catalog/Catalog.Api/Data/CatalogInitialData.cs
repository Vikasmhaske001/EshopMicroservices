using Marten.Schema;

namespace Catalog.Api.Data;

public class CatalogInitialData : IInitialData
{
    private const string PhoneDescription = "This phone is the company's biggest change to its flagship smartphone in years. It includes a borderless.";

    public async Task Populate(IDocumentStore store, CancellationToken cancellation)
    {
        using IDocumentSession session = store.LightweightSession();

        bool hasProducts = await session.Query<Product>().AnyAsync(cancellation);
        if (hasProducts)
        {
            return;
        }

        List<Product> products = GetPreconfiguredProducts();
        session.Store<Product>(products);
        await session.SaveChangesAsync(cancellation);
    }

    private static List<Product> GetPreconfiguredProducts()
    {
        List<Product> products = new List<Product>();

        products.Add(CreateProduct("5334c996-8457-4cf0-815c-ed2b77c4ff61", "IPhone X", "iphone-x.jpg", 79999.00M, "Smart Phone"));
        products.Add(CreateProduct("c67d6323-e8b1-4bdf-9a75-b0d0d2e7e914", "Samsung 10", "samsung-10.jpg", 69999.00M, "Smart Phone"));
        products.Add(CreateProduct("4f136e9f-ff8c-4c1f-9a33-d12f689bdab8", "Huawei Plus", "huawei-plus.jpg", 54999.00M, "White Appliances"));
        products.Add(CreateProduct("6ec1297b-ec0a-4aa1-be25-6726e3b51a27", "Xiaomi Mi 9", "xiaomi-mi-9.jpg", 39999.00M, "White Appliances"));
        products.Add(CreateProduct("b786103d-c621-4f5a-b498-23452610f88c", "HTC U11+ Plus", "htc-u11-plus.jpg", 31999.00M, "Smart Phone"));
        products.Add(CreateProduct("c4bbc4a2-4555-45d8-97cc-2a99b2167bff", "LG G7 ThinQ", "lg-g7-thinq.jpg", 19999.00M, "Home Kitchen"));
        products.Add(CreateProduct("93170c85-7795-489c-8e8f-7dcf3b4f4188", "Panasonic Lumix", "panasonic-lumix.jpg", 19999.00M, "Camera"));

        return products;
    }

    private static Product CreateProduct(string id, string name, string imageFile, decimal price, string category)
    {
        Product product = new Product();
        product.Id = new Guid(id);
        product.Name = name;
        product.Description = PhoneDescription;
        product.ImageFile = imageFile;
        product.Price = price;
        product.Categories.Add(category);
        return product;
    }
}
