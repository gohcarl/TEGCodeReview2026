namespace TEGCodeReview.Models;

public enum SeatStatus
{
    Available = 0,
    Held = 1,
    Sold = 2
}

public class Seat
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public int TicketTypeId { get; set; }

    public string Section { get; set; } = string.Empty;

    public string Row { get; set; } = string.Empty;

    public int Number { get; set; }

    public SeatStatus Status { get; set; }

    public string Label => $"{Section} {Row}{Number}";
}
