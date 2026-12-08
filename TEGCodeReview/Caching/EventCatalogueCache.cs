using Microsoft.EntityFrameworkCore;
using TEGCodeReview.Data;

namespace TEGCodeReview.Caching;

/// <summary>
/// Keeps event and ticket type details in memory so that hot on-sales don't read them
/// from the database on every request.
/// </summary>
public sealed class EventCatalogueCache : IEventCatalogueCache
{
    private readonly Dictionary<int, CacheEntry> _entries = new();
    private readonly TicketingDbContext _db;
    private readonly TimeSpan _timeToLive;
    private readonly ILogger<EventCatalogueCache> _logger;

    public EventCatalogueCache(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<EventCatalogueCache> logger)
    {
        // The cache lives for the lifetime of the app, so it uses its own scope for data access.
        _db = scopeFactory.CreateScope().ServiceProvider.GetRequiredService<TicketingDbContext>();
        _timeToLive = TimeSpan.FromMinutes(configuration.GetValue("Caching:EventTtlMinutes", 30));
        _logger = logger;
    }

    public async ValueTask<EventSnapshot?> GetEventAsync(int eventId, CancellationToken cancellationToken = default)
    {
        if (_entries.TryGetValue(eventId, out var entry) && entry.ExpiresAtUtc > DateTime.UtcNow)
        {
            return entry.Snapshot;
        }

        var evt = await _db.Events
            .Include(e => e.TicketTypes)
            .SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken);

        if (evt is null)
        {
            return null;
        }

        var snapshot = new EventSnapshot(
            evt.Id,
            evt.Code,
            evt.Name,
            evt.Venue,
            evt.StartsAtUtc,
            evt.OnSaleAtUtc,
            evt.MaxTicketsPerBasket,
            evt.TicketTypes.Select(t => new TicketTypeSnapshot(t.Id, t.Name, t.Price)).ToList());

        _entries[eventId] = new CacheEntry(snapshot, DateTime.UtcNow.Add(_timeToLive));
        _logger.LogDebug("Cached event {EventId} for {TimeToLive}", eventId, _timeToLive);

        return snapshot;
    }

    public void Invalidate(int eventId) => _entries.Remove(eventId);

    private sealed record CacheEntry(EventSnapshot Snapshot, DateTime ExpiresAtUtc);
}
