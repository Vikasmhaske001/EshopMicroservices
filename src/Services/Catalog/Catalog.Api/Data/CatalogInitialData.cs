using Marten.Schema;

namespace Catalog.Api.Data;

public class CatalogInitialData : IInitialData
{
    private const string PhoneDescription = "This phone is the company's biggest change to its flagship smartphone in years. It includes a borderless.";

    private const string SmartPhone = "Smart Phone";
    private const string Camera = "Camera";
    private const string WhiteAppliances = "White Appliances";
    private const string HomeKitchen = "Home Kitchen";

    /// <summary>
    /// Adds every seed product that isn't in the catalog yet (matched by id), and gives an existing
    /// seed product its seed photo if it has none. Everything else about existing products,
    /// including admin edits and admin-chosen photos, is left alone, so new seed data also reaches a
    /// database that was seeded earlier.
    /// </summary>
    public async Task Populate(IDocumentStore store, CancellationToken cancellation)
    {
        using IDocumentSession session = store.LightweightSession();

        List<Product> seedProducts = GetPreconfiguredProducts();
        Guid[] seedIds = seedProducts.Select(p => p.Id).ToArray();

        IReadOnlyList<Product> existing = await session.Query<Product>()
            .Where(p => p.Id.IsOneOf(seedIds))
            .ToListAsync(cancellation);
        Dictionary<Guid, Product> existingById = existing.ToDictionary(p => p.Id);

        List<Product> toStore = new List<Product>();
        foreach (Product seed in seedProducts)
        {
            if (!existingById.TryGetValue(seed.Id, out Product? current))
            {
                toStore.Add(seed);
            }
            else if (string.IsNullOrWhiteSpace(current.ImageFile) && !string.IsNullOrWhiteSpace(seed.ImageFile))
            {
                current.ImageFile = seed.ImageFile;
                toStore.Add(current);
            }
        }

        if (toStore.Count == 0)
        {
            return;
        }

        session.Store<Product>(toStore);
        await session.SaveChangesAsync(cancellation);
    }

    private static List<Product> GetPreconfiguredProducts()
    {
        List<Product> products = new List<Product>();

        // Photos live in wwwroot/images/products; credits.json and ATTRIBUTION.md list their sources.
        // Original seed products.
        products.Add(CreateProduct("5334c996-8457-4cf0-815c-ed2b77c4ff61", "IPhone X", "iphone-x.jpg", 79999.00M, SmartPhone));
        products.Add(CreateProduct("c67d6323-e8b1-4bdf-9a75-b0d0d2e7e914", "Samsung 10", "samsung-10.jpg", 69999.00M, SmartPhone));
        products.Add(CreateProduct("4f136e9f-ff8c-4c1f-9a33-d12f689bdab8", "Huawei Plus", "huawei-plus.jpg", 54999.00M, WhiteAppliances));
        products.Add(CreateProduct("6ec1297b-ec0a-4aa1-be25-6726e3b51a27", "Xiaomi Mi 9", "xiaomi-mi-9.jpg", 39999.00M, WhiteAppliances));
        products.Add(CreateProduct("b786103d-c621-4f5a-b498-23452610f88c", "HTC U11+ Plus", "htc-u11-plus.jpg", 31999.00M, SmartPhone));
        products.Add(CreateProduct("c4bbc4a2-4555-45d8-97cc-2a99b2167bff", "LG G7 ThinQ", "lg-g7-thinq.jpg", 19999.00M, HomeKitchen));
        products.Add(CreateProduct("93170c85-7795-489c-8e8f-7dcf3b4f4188", "Panasonic Lumix", "panasonic-lumix.jpg", 19999.00M, Camera));

        // Added products.
        // Smart phones
        products.Add(CreateProduct("d7eb9a0d-d804-4bab-93c3-b6489aab8757", "Google Pixel 8", "google-pixel-8.jpg", 59999.00M, SmartPhone,
            "6.2-inch OLED display, Tensor G3 chip and a 50 MP main camera with Magic Eraser."));
        products.Add(CreateProduct("8999d7e9-23d8-40d5-8234-28e16ca04dd4", "OnePlus 12", "oneplus-12.jpg", 64999.00M, SmartPhone,
            "Snapdragon 8 Gen 3, 6.82-inch 120 Hz display and 80 W fast charging."));
        products.Add(CreateProduct("89e8db75-032e-4ddd-91ee-73fef0b322af", "Nothing Phone (2)", "nothing-phone-2.jpg", 36999.00M, SmartPhone,
            "Transparent design with the Glyph light interface and a 6.7-inch LTPO display."));
        products.Add(CreateProduct("01b647e9-a2a8-4ee0-a05d-855c5f7786af", "Motorola Edge 50", "motorola-edge-50.jpg", 27999.00M, SmartPhone,
            "Slim, water-resistant phone with a curved pOLED display and 68 W charging."));
        products.Add(CreateProduct("5ba2d60c-819c-4f1c-a52a-ecd8ff63e031", "Redmi Note 13 Pro", "redmi-note-13-pro.jpg", 23999.00M, SmartPhone,
            "200 MP camera, 6.67-inch AMOLED screen and a 5100 mAh battery."));
        products.Add(CreateProduct("e0c49d27-04a3-47b0-9d10-de75df7b8bd3", "Samsung Galaxy A55", "samsung-galaxy-a55.jpg", 39999.00M, SmartPhone,
            "Metal frame, IP67 rating and four years of Android updates."));

        // Cameras
        products.Add(CreateProduct("ffffdff0-7cc7-40bc-b4c9-277381fc6861", "Canon EOS R50", "canon-eos-r50.jpg", 68999.00M, Camera,
            "Compact mirrorless camera with a 24.2 MP sensor and 4K video, kit lens included."));
        products.Add(CreateProduct("2a6837c8-92f3-4d9a-a984-ab9d78c2912c", "Sony Alpha ZV-E10", "sony-zv-e10.jpg", 61999.00M, Camera,
            "Interchangeable-lens vlogging camera with a flip-out screen and directional mic."));
        products.Add(CreateProduct("bd12815b-8949-4a90-a792-77d72bb1bc64", "Nikon Z50", "nikon-z50.jpg", 79999.00M, Camera,
            "DX-format mirrorless body with 20.9 MP sensor, 11 fps shooting and a tilting touchscreen."));
        products.Add(CreateProduct("d3864fa9-468d-4c29-bd23-2a6656bcf2de", "Fujifilm Instax Mini 12", "instax-mini-12.jpg", 7999.00M, Camera,
            "Instant camera with automatic exposure and a close-up mode for selfies."));
        products.Add(CreateProduct("423e9f52-fbd6-4c80-80e0-addf84389378", "GoPro Hero 12", "gopro-hero-12.jpg", 37999.00M, Camera,
            "Waterproof action camera shooting 5.3K video with HyperSmooth stabilisation."));
        products.Add(CreateProduct("4da17e21-5e31-4f85-bab3-a2d54ce592ea", "DJI Osmo Pocket 3", "dji-osmo-pocket-3.jpg", 49999.00M, Camera,
            "Pocket gimbal camera with a 1-inch sensor and a rotating 2-inch screen."));

        // White appliances
        products.Add(CreateProduct("8f2f1883-bb5b-413c-9b56-83638ebf072c", "LG 8 kg Front Load Washer", "lg-front-load-washer.jpg", 36990.00M, WhiteAppliances,
            "Inverter direct-drive motor, steam wash and 1200 rpm spin."));
        products.Add(CreateProduct("aecfe9b6-a3e8-41a4-bc46-e2567ede78b8", "Samsung 253 L Refrigerator", "samsung-refrigerator.jpg", 27490.00M, WhiteAppliances,
            "Frost-free double-door fridge with a digital inverter compressor."));
        products.Add(CreateProduct("f2bf45d2-658a-419b-91be-00454d17899d", "Whirlpool 7 kg Top Load Washer", "whirlpool-top-load-washer.jpg", 17990.00M, WhiteAppliances,
            "Fully automatic washer with hard-water wash and 12 programmes."));
        products.Add(CreateProduct("57b56cc2-99f5-4fe7-b4ff-d62be34a321e", "Bosch 13 Place Dishwasher", "bosch-dishwasher.jpg", 42990.00M, WhiteAppliances,
            "Freestanding dishwasher with six programmes and a hygiene-plus rinse."));
        products.Add(CreateProduct("0d656b92-899b-4c4b-8615-e46eb4ea6ac0", "IFB 30 L Convection Microwave", "ifb-microwave.jpg", 15490.00M, WhiteAppliances,
            "Convection, grill and microwave modes with 101 auto-cook menus."));
        products.Add(CreateProduct("94cd806a-3922-452b-85a2-311eb7315895", "Voltas 1.5 Ton Split AC", "voltas-split-ac.jpg", 34990.00M, WhiteAppliances,
            "3-star inverter split air conditioner with copper condenser."));

        // Home and kitchen
        products.Add(CreateProduct("2f2bbec4-3564-4b14-b71c-8f49b0aacdb8", "Philips Air Fryer HD9200", "philips-air-fryer.jpg", 7999.00M, HomeKitchen,
            "4.1 L air fryer that fries, bakes and roasts with little or no oil."));
        products.Add(CreateProduct("b9daab33-edc7-45c6-8353-3bc295fba5d0", "Prestige Induction Cooktop", "prestige-induction-cooktop.jpg", 2999.00M, HomeKitchen,
            "1600 W induction cooktop with preset Indian menus and auto shut-off."));
        products.Add(CreateProduct("615b7705-ed78-40d7-8b3a-d10121da5aab", "Bajaj Mixer Grinder 750 W", "bajaj-mixer-grinder.jpg", 3999.00M, HomeKitchen,
            "Three stainless-steel jars for wet grinding, dry grinding and chutneys."));
        products.Add(CreateProduct("8af79fe3-9ff6-43dd-97bd-df1bf5cdaa4f", "Hawkins Pressure Cooker 5 L", "hawkins-pressure-cooker.jpg", 2499.00M, HomeKitchen,
            "Hard-anodised aluminium pressure cooker that works on gas and induction."));
        products.Add(CreateProduct("c977e5ae-ed8e-41a3-a87e-ad227ba29749", "Morphy Richards OTG 28 L", "morphy-richards-otg.jpg", 8999.00M, HomeKitchen,
            "Oven-toaster-grill with motorised rotisserie and convection fan."));
        products.Add(CreateProduct("ea800d1c-39ee-4b86-a3b3-ea4bbad5b100", "Kent Electric Kettle 1.8 L", "kent-electric-kettle.jpg", 1499.00M, HomeKitchen,
            "Stainless-steel kettle with auto shut-off and boil-dry protection."));

        return products;
    }

    private static Product CreateProduct(string id, string name, string imageFile, decimal price, string category,
        string description = PhoneDescription)
    {
        Product product = new Product();
        product.Id = new Guid(id);
        product.Name = name;
        product.Description = description;
        product.ImageFile = imageFile;
        product.Price = price;
        product.Categories.Add(category);
        return product;
    }
}
