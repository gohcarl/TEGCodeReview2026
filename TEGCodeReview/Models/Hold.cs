namespace TEGCodeReview.Models;

public enum HoldStatus
{
    Active = 0,
    Converted = 1,
    Expired = 2,
    Released = 3
}

public class Hold
{
    public Guid Id { get; set; }

    public Guid BasketId { get; set; }

    public int EventId { get; set; }

    public int TicketTypeId { get; set; }

    public int Quantity { get; set; }

    public HoldStatus Status { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public string? PromoCode { get; set; }

    /// <summary>
    /// Total in AUD quoted to the customer when the hold was placed. Checkout charges this amount,
    /// so the customer pays what they were shown even if prices change during the hold.
    /// </summary>
    public decimal QuotedTotal { get; set; }
}

public class HoldSeat
{
    public Guid HoldId { get; set; }

    public int SeatId { get; set; }

    public Seat? Seat { get; set; }
}
