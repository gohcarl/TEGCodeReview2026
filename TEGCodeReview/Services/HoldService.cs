using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TEGCodeReview.Contracts;
using TEGCodeReview.Data;
using TEGCodeReview.Models;

namespace TEGCodeReview.Services;

public interface IHoldService
{
    Task<HoldResponse> PlaceHoldAsync(Guid basketId, PlaceHoldRequest request, CancellationToken cancellationToken = default);
}

public sealed class HoldService : IHoldService
{
    private readonly TicketingDbContext _db;
    private readonly IPricingService _pricing;
    private readonly HoldOptions _options;
    private readonly ILogger<HoldService> _logger;

    public HoldService(
        TicketingDbContext db,
        IPricingService pricing,
        IOptions<HoldOptions> options,
        ILogger<HoldService> logger)
    {
        _db = db;
        _pricing = pricing;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<HoldResponse> PlaceHoldAsync(
        Guid basketId,
        PlaceHoldRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Placing hold for basket {BasketId}: {@Request}", basketId, request);

        // Price the request up front so the customer sees the total alongside their hold.
        var promotion = await _pricing.FindPromotionAsync(request.PromoCode, cancellationToken);
        var price = _pricing.PriceHold(request.EventId, request.TicketTypeId, request.Quantity, promotion);

        var ticketType = await _db.TicketTypes
                             .AsNoTracking()
                             .SingleOrDefaultAsync(
                                 t => t.Id == request.TicketTypeId && t.EventId == request.EventId,
                                 cancellationToken)
                         ?? throw new KeyNotFoundException(
                             $"Ticket type {request.TicketTypeId} was not found for event {request.EventId}.");

        var basket = await _db.Baskets.FindAsync(new object[] { basketId }, cancellationToken);
        if (basket is null)
        {
            basket = new Basket
            {
                Id = basketId,
                Status = BasketStatus.Open,
                CustomerEmail = request.CustomerEmail,
                CreatedAtUtc = DateTime.UtcNow
            };
            _db.Baskets.Add(basket);
        }
        else if (basket.Status != BasketStatus.Open)
        {
            throw new InvalidOperationException("This basket has already been checked out.");
        }

        var seats = await _db.Seats
            .Where(s => s.EventId == request.EventId
                        && s.TicketTypeId == ticketType.Id
                        && s.Status == SeatStatus.Available)
            .OrderBy(s => s.Section)
            .ThenBy(s => s.Row)
            .ThenBy(s => s.Number)
            .Take(request.Quantity)
            .ToListAsync(cancellationToken);

        if (seats.Count < request.Quantity)
        {
            throw new InvalidOperationException($"Only {seats.Count} {ticketType.Name} tickets are available.");
        }

        var now = DateTime.UtcNow;
        var hold = new Hold
        {
            Id = Guid.NewGuid(),
            BasketId = basket.Id,
            EventId = request.EventId,
            TicketTypeId = ticketType.Id,
            Quantity = seats.Count,
            Status = HoldStatus.Active,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(_options.DurationMinutes),
            PromoCode = promotion?.Code,
            QuotedTotal = price.Total
        };

        _db.Holds.Add(hold);
        foreach (var seat in seats)
        {
            seat.Status = SeatStatus.Held;
            _db.HoldSeats.Add(new HoldSeat { HoldId = hold.Id, SeatId = seat.Id });
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Hold {HoldId} placed on {SeatCount} seats for event {EventId}",
            hold.Id, seats.Count, request.EventId);

        return new HoldResponse(
            hold.Id,
            basket.Id,
            request.EventId,
            ticketType.Name,
            hold.Quantity,
            seats.Select(s => s.Label).ToList(),
            price,
            hold.ExpiresAtUtc);
    }
}
