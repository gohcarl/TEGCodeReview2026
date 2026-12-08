using System.ComponentModel.DataAnnotations;

namespace TEGCodeReview.Contracts;

public sealed record PlaceHoldRequest
{
    [Required]
    public int EventId { get; init; }

    [Required]
    public int TicketTypeId { get; init; }

    [Range(1, 8)]
    public int Quantity { get; init; }

    [Required, EmailAddress]
    public string CustomerEmail { get; init; } = string.Empty;

    [StringLength(32)]
    public string? PromoCode { get; init; }
}

public sealed record HoldResponse(
    Guid HoldId,
    Guid BasketId,
    int EventId,
    string TicketType,
    int Quantity,
    IReadOnlyList<string> Seats,
    HoldPrice Price,
    DateTime ExpiresAtUtc);

public sealed record HoldPrice(
    decimal UnitPrice,
    decimal DiscountPerTicket,
    decimal BookingFeePerTicket,
    decimal Total,
    decimal GstIncluded,
    string Currency);
