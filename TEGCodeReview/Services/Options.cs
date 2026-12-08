namespace TEGCodeReview.Services;

public sealed class HoldOptions
{
    public const string SectionName = "Holds";

    public int DurationMinutes { get; set; } = 10;

    public int SweepIntervalSeconds { get; set; } = 30;
}

public sealed class PricingOptions
{
    public const string SectionName = "Pricing";

    /// <summary>
    /// Booking fee charged per ticket, in AUD (GST inclusive).
    /// </summary>
    public decimal BookingFeePerTicket { get; set; } = 6.95m; 
}
