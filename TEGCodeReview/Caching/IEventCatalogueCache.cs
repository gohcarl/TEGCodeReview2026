namespace TEGCodeReview.Caching;

public interface IEventCatalogueCache
{
    ValueTask<EventSnapshot?> GetEventAsync(int eventId, CancellationToken cancellationToken = default);

    void Invalidate(int eventId);
}

public sealed record EventSnapshot(
    int Id,
    string Code,
    string Name,
    string Venue,
    DateTime StartsAtUtc,
    DateTime OnSaleAtUtc,
    int MaxTicketsPerBasket,
    IReadOnlyList<TicketTypeSnapshot> TicketTypes)
{
    public TicketTypeSnapshot? FindTicketType(int ticketTypeId) =>
        TicketTypes.FirstOrDefault(t => t.Id == ticketTypeId);
}

public sealed record TicketTypeSnapshot(int Id, string Name, decimal Price);
