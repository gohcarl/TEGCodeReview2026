using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TEGCodeReview.Models;

namespace TEGCodeReview.Data;

/// <summary>
/// Loads the mock catalogue from SeedData/*.json for local development.
/// </summary>
public static class SeedDataLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task SeedAsync(
        TicketingDbContext db,
        string contentRootPath,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (await db.Events.AnyAsync(cancellationToken))
        {
            return;
        }

        var seedDirectory = Path.Combine(contentRootPath, "SeedData");
        var events = await ReadAsync<List<EventSeed>>(Path.Combine(seedDirectory, "events.json"), cancellationToken);
        var inventory = await ReadAsync<List<InventorySeed>>(Path.Combine(seedDirectory, "inventory.json"), cancellationToken);
        var promotions = await ReadAsync<List<PromotionSeed>>(Path.Combine(seedDirectory, "promotions.json"), cancellationToken);

        var eventsByCode = new Dictionary<string, Event>(StringComparer.OrdinalIgnoreCase);
        foreach (var seed in events)
        {
            var evt = new Event
            {
                Code = seed.Code,
                Name = seed.Name,
                Venue = seed.Venue,
                StartsAtUtc = seed.StartsAtUtc,
                OnSaleAtUtc = seed.OnSaleAtUtc,
                MaxTicketsPerBasket = seed.MaxTicketsPerBasket,
                TicketTypes = seed.TicketTypes
                    .Select(t => new TicketType { Name = t.Name, Price = t.Price })
                    .ToList()
            };

            db.Events.Add(evt);
            eventsByCode[evt.Code] = evt;
        }

        await db.SaveChangesAsync(cancellationToken);

        var seats = new List<Seat>();
        foreach (var block in inventory)
        {
            var evt = eventsByCode[block.EventCode];
            var ticketType = evt.TicketTypes.Single(t => t.Name == block.TicketType);

            foreach (var row in block.Rows)
            {
                for (var number = 1; number <= block.SeatsPerRow; number++)
                {
                    seats.Add(new Seat
                    {
                        EventId = evt.Id,
                        TicketTypeId = ticketType.Id,
                        Section = block.Section,
                        Row = row,
                        Number = number,
                        Status = SeatStatus.Available
                    });
                }
            }
        }

        db.Seats.AddRange(seats);

        foreach (var promotion in promotions)
        {
            db.DiscountRules.Add(new DiscountRule
            {
                Code = promotion.Code,
                PercentOff = promotion.PercentOff,
                EventId = promotion.EventCode is null ? null : eventsByCode[promotion.EventCode].Id,
                ValidFromUtc = promotion.ValidFromUtc,
                ValidToUtc = promotion.ValidToUtc,
                IsActive = promotion.IsActive
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seeded {EventCount} events, {SeatCount} seats and {PromotionCount} promotions",
            events.Count, seats.Count, promotions.Count);
    }

    private static async Task<T> ReadAsync<T>(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken)
               ?? throw new InvalidOperationException($"Seed file '{path}' is empty.");
    }

    private sealed record EventSeed(
        string Code,
        string Name,
        string Venue,
        DateTime StartsAtUtc,
        DateTime OnSaleAtUtc,
        int MaxTicketsPerBasket,
        List<TicketTypeSeed> TicketTypes);

    private sealed record TicketTypeSeed(string Name, decimal Price);

    private sealed record InventorySeed(string EventCode, string TicketType, string Section, List<string> Rows, int SeatsPerRow);

    private sealed record PromotionSeed(
        string Code,
        decimal PercentOff,
        string? EventCode,
        DateTime ValidFromUtc,
        DateTime ValidToUtc,
        bool IsActive);
}
