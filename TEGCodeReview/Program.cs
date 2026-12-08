using Microsoft.AspNetCore.HttpLogging;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TEGCodeReview.Caching;
using TEGCodeReview.Contracts;
using TEGCodeReview.Data;
using TEGCodeReview.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TicketingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Ticketing")));

builder.Services.Configure<HoldOptions>(builder.Configuration.GetSection(HoldOptions.SectionName));
builder.Services.Configure<PricingOptions>(builder.Configuration.GetSection(PricingOptions.SectionName));

builder.Services.AddSingleton<IEventCatalogueCache, EventCatalogueCache>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddScoped<IHoldService, HoldService>();
builder.Services.AddHostedService<HoldExpiryWorker>();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Basket Holds API";
        document.Info.Description = "Places temporary holds on seats while a customer completes their purchase.";
        return Task.CompletedTask;
    });
});

builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestPropertiesAndHeaders
                            | HttpLoggingFields.RequestBody
                            | HttpLoggingFields.ResponseStatusCode;
    options.RequestBodyLogLimit = 4096;
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<TicketingDbContext>();
    await db.Database.EnsureDeletedAsync();
    await db.Database.EnsureCreatedAsync();
    await SeedDataLoader.SeedAsync(db, app.Environment.ContentRootPath, app.Logger);

    app.MapOpenApi();
    app.MapScalarApiReference(options => options
        .WithTitle("Basket Holds API")
        .DisableDefaultFonts()
        .DisableTelemetry());
}

app.UseHttpLogging();


app.MapPost("/api/v1/baskets/{basketId:guid}/holds", async (
        Guid basketId,
        PlaceHoldRequest request,
        IHoldService holdService,
        ILogger<Program> logger) =>
    {
        try
        {
            var hold = await holdService.PlaceHoldAsync(basketId, request);
            return Results.Created($"/api/v1/baskets/{basketId}/holds/{hold.HoldId}", hold);
        }
        catch (KeyNotFoundException ex)
        {
            return Results.NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to place hold for basket {BasketId}", basketId);
            return Results.Problem(
                title: "Could not place hold",
                detail: ex.ToString(),
                statusCode: StatusCodes.Status500InternalServerError);
        }
    })
    .WithName("PlaceHold")
    .WithTags("Holds")
    .WithSummary("Hold the best available seats for a ticket type")
    .WithDescription("Holds the requested number of seats and returns the quoted price in AUD, including any promo code discount.")
    .Produces<HoldResponse>(StatusCodes.Status201Created)
    .ProducesValidationProblem()
    .Produces(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status500InternalServerError);

app.Run();
