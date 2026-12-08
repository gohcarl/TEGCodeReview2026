using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TEGCodeReview.Caching;
using TEGCodeReview.Contracts;
using TEGCodeReview.Data;
using TEGCodeReview.Models;

namespace TEGCodeReview.Services;

public interface IPricingService
{
    Task<DiscountRule?> FindPromotionAsync(string? promoCode, CancellationToken cancellationToken = default);

    HoldPrice PriceHold(int eventId, int ticketTypeId, int quantity, DiscountRule? promotion = null);
}

public sealed class PricingService : IPricingService
{
    private readonly TicketingDbContext _db;
    private readonly IEventCatalogueCache _events;
    private readonly PricingOptions _options;

    public PricingService(TicketingDbContext db, IEventCatalogueCache events, IOptions<PricingOptions> options)
    {
        _db = db;
        _events = events;
        _options = options.Value;
    }

    public async Task<DiscountRule?> FindPromotionAsync(string? promoCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(promoCode))
        {
            return null;
        }

        // Problem - SQL injection
        // Promo codes are case-insensitive, which needs the NOCASE collation on SQLite.
        var sql = $"SELECT * FROM DiscountRules WHERE Code = '@code' COLLATE NOCASE AND IsActive = 1";
        
        var rule = await _db.DiscountRules
            .FromSqlRaw(sql)
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var now = DateTime.UtcNow;
        return rule is not null && rule.ValidFromUtc <= now && now <= rule.ValidToUtc ? rule : null;
    }

    public HoldPrice PriceHold(int eventId, int ticketTypeId, int quantity, DiscountRule? promotion = null)
    {
        var ticketType = GetTicketType(eventId, ticketTypeId);

        var discountPerTicket = promotion is not null && (promotion.EventId is null || promotion.EventId == eventId)
            ? Math.Round(ticketType.Price * promotion.PercentOff / 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        var total = (ticketType.Price - discountPerTicket + _options.BookingFeePerTicket) * quantity;

        return new HoldPrice(
            UnitPrice: ticketType.Price,
            DiscountPerTicket: discountPerTicket,
            BookingFeePerTicket: _options.BookingFeePerTicket,
            Total: total,
            GstIncluded: Math.Round(total / 11m, 2, MidpointRounding.AwayFromZero),
            Currency: "AUD");
    }

    private TicketTypeSnapshot GetTicketType(int eventId, int ticketTypeId)
    {
        // Event details are almost always cached, so take the synchronous fast path when we can.
        // Problem - don't force task execution immediately
        var pending = _events.GetEventAsync(eventId);
        var snapshot = pending.IsCompletedSuccessfully
            ? pending.Result
            : pending.AsTask().GetAwaiter().GetResult();

        return snapshot?.FindTicketType(ticketTypeId)
               ?? throw new KeyNotFoundException($"Ticket type {ticketTypeId} was not found for event {eventId}.");
    }
}
