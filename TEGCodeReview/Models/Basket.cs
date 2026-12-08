namespace TEGCodeReview.Models;

public enum BasketStatus
{
    Open = 0,
    CheckedOut = 1
}

public class Basket
{
    public Guid Id { get; set; }

    public BasketStatus Status { get; set; }

    /// <summary>
    /// Used by the notifications service to remind the customer before their hold expires.
    /// </summary>
    public string CustomerEmail { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public List<Hold> Holds { get; set; } = new();
}
