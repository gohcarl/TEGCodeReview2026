namespace TEGCodeReview.Models;

public class DiscountRule
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Percentage taken off the ticket price (0-100). Booking fees aren't discounted.
    /// </summary>
    public decimal PercentOff { get; set; }

    /// <summary>
    /// When set, the code only applies to tickets for this event.
    /// </summary>
    public int? EventId { get; set; }

    public DateTime ValidFromUtc { get; set; }

    public DateTime ValidToUtc { get; set; }

    public bool IsActive { get; set; }
}
