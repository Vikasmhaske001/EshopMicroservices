using BuildingBlocks.Auth;
using BuildingBlocks.Behaviors;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Logging;
using BuildingBlocks.Swagger;
using Catalog.Api.Data;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string databaseConnection = builder.Configuration.GetConnectionString("Database")!;

builder.AddSerilogDefaults("Catalog.Api");

builder.Services.AddCarter();
builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.AdminOnly, policy => policy.RequireRole(AppRoles.Admin));
});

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
}).UseLightweightSessions();

if (builder.Environment.IsDevelopment())
{
    builder.Services.InitializeMartenWith<CatalogInitialData>();
}

builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHealthChecks()
    .AddNpgSql(databaseConnection);

builder.Services.AddSwaggerWithJwtAuth("Catalog.Api");

WebApplication app = builder.Build();

app.UseCorrelationId();
app.UseExceptionHandler();
app.UseSwaggerWithUi();

StaticFileOptions staticFileOptions = new StaticFileOptions();
staticFileOptions.OnPrepareResponse = context =>
{
    context.Context.Response.Headers.CacheControl = "public,max-age=86400";
};
app.UseStaticFiles(staticFileOptions);

app.UseAuthentication();
app.UseAuthorization();

app.MapCarter();

HealthCheckOptions healthOptions = new HealthCheckOptions();
healthOptions.ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse;
app.UseHealthChecks("/health", healthOptions);

app.Run();
