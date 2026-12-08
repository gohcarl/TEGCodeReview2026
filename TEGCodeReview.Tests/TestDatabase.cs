using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TEGCodeReview.Caching;
using TEGCodeReview.Data;
using TEGCodeReview.Models;

namespace TEGCodeReview.Tests;

/// <summary>
/// An isolated in-memory SQLite database seeded with one small event.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    public const int EventId = 1;
    public const int StandardTicketTypeId = 1;
    public const int PremiumTicketTypeId = 2;
    public const int StandardSeatCount = 10;
    public const decimal StandardPrice = 99.90m;
    public const decimal PremiumPrice = 189.90m;

    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<TicketingDbContext> _options;

    private TestDatabase(SqliteConnection connection)
    {
        _connection = connection;
        _options = new DbContextOptionsBuilder<TicketingDbContext>()
            .UseSqlite(connection)
            .Options;
    }

    public static EventSnapshot Snapshot { get; } = new(
        EventId,
        "TEST-001",
        "Test Event",
        "Test Venue",
        new DateTime(2027, 6, 1, 9, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        8,
        new[]
        {
            new TicketTypeSnapshot(StandardTicketTypeId, "Standard", StandardPrice),
            new TicketTypeSnapshot(PremiumTicketTypeId, "Premium", PremiumPrice)
        });

    public static async Task<TestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var database = new TestDatabase(connection);
        await using var db = database.CreateContext();
        await db.Database.EnsureCreatedAsync();

        db.Events.Add(new Event
        {
            Id = EventId,
            Code = Snapshot.Code,
            Name = Snapshot.Name,
            Venue = Snapshot.Venue,
            StartsAtUtc = Snapshot.StartsAtUtc,
            OnSaleAtUtc = Snapshot.OnSaleAtUtc,
            MaxTicketsPerBasket = Snapshot.MaxTicketsPerBasket,
            TicketTypes =
            {
                new TicketType { Id = StandardTicketTypeId, Name = "Standard", Price = StandardPrice },
                new TicketType { Id = PremiumTicketTypeId, Name = "Premium", Price = PremiumPrice }
            }
        });

        for (var number = 1; number <= StandardSeatCount; number++)
        {
            db.Seats.Add(new Seat { EventId = EventId, TicketTypeId = StandardTicketTypeId, Section = "A", Row = "A", Number = number });
        }

        for (var number = 1; number <= 4; number++)
        {
            db.Seats.Add(new Seat { EventId = EventId, TicketTypeId = PremiumTicketTypeId, Section = "P", Row = "A", Number = number });
        }

        await db.SaveChangesAsync();
        return database;
    }

    public TicketingDbContext CreateContext() => new(_options);

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
}

public sealed class FakeEventCatalogueCache : IEventCatalogueCache
{
    private readonly Dictionary<int, EventSnapshot> _events;

    public FakeEventCatalogueCache(params EventSnapshot[] events)
    {
        _events = events.ToDictionary(e => e.Id);
    }

    public ValueTask<EventSnapshot?> GetEventAsync(int eventId, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(_events.GetValueOrDefault(eventId));

    public void Invalidate(int eventId)
    {
    }
}
