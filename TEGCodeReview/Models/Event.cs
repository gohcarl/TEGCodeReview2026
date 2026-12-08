namespace TEGCodeReview.Models;

public class Event
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Venue { get; set; } = string.Empty;

    public DateTime StartsAtUtc { get; set; }

    public DateTime OnSaleAtUtc { get; set; }

    public int MaxTicketsPerBasket { get; set; } = 8;

    public List<TicketType> TicketTypes { get; set; } = new();
}

public class TicketType
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Face value in AUD, GST inclusive.
    /// </summary>
    public decimal Price { get; set; }

    public Event? Event { get; set; }
}
