using Basket.API.Catalog;
using BuildingBlocks.Auth;
using BuildingBlocks.Behaviors;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Logging;
using BuildingBlocks.Messaging.MassTransit;
using BuildingBlocks.Swagger;
using Discount.Grpc;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string databaseConnection = builder.Configuration.GetConnectionString("Database")!;
string redisConnection = builder.Configuration.GetConnectionString("Redis")!;
string discountUrl = builder.Configuration["GrpcSettings:DiscountUrl"]!;
string catalogUrl = builder.Configuration["CatalogSettings:Url"]!;

builder.AddSerilogDefaults("Basket.API");

builder.Services.AddCarter();
builder.Services.AddHttpContextAccessor();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization();

builder.Services.AddMediatR(config =>
{
    config.RegisterServicesFromAssembly(typeof(Program).Assembly);
    config.AddOpenBehavior(typeof(ValidationBehavior<,>));
    config.AddOpenBehavior(typeof(LoggingBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

builder.Services.AddMarten(options =>
{
    options.Connection(databaseConnection);
    options.Schema.For<ShoppingCart>().Identity(cart => cart.UserName);
}).UseLightweightSessions();

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnection;
});

builder.Services.AddScoped<IBasketRepository, BasketRepository>();
builder.Services.Decorate<IBasketRepository, CachedBasketRepository>();

builder.Services.AddGrpcClient<DiscountProtoService.DiscountProtoServiceClient>(options =>
{
    options.Address = new Uri(discountUrl);
})
.ConfigurePrimaryHttpMessageHandler(() =>
{
    HttpClientHandler handler = new HttpClientHandler();
    handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
    return handler;
});

// Basket prices come from Catalog.API, never from the client.
builder.Services.AddHttpClient<ICatalogClient, CatalogClient>(client =>
{
    client.BaseAddress = new Uri(catalogUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddMessageBroker(builder.Configuration);

builder.Services.AddExceptionHandler<CustomExceptionHandler>();

builder.Services.AddHealthChecks()
    .AddNpgSql(databaseConnection)
    .AddRedis(redisConnection);

builder.Services.AddSwaggerWithJwtAuth("Basket.API");

WebApplication app = builder.Build();

app.UseCorrelationId();
app.UseExceptionHandler(options => { });
app.UseSwaggerWithUi();
app.UseAuthentication();
app.UseAuthorization();

app.MapCarter();

HealthCheckOptions healthOptions = new HealthCheckOptions();
healthOptions.ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse;
app.UseHealthChecks("/health", healthOptions);

app.Run();
