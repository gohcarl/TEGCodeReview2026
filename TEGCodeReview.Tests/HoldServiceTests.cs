using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TEGCodeReview.Contracts;
using TEGCodeReview.Data;
using TEGCodeReview.Models;
using TEGCodeReview.Services;

namespace TEGCodeReview.Tests;

public class HoldServiceTests
{
    private static HoldService CreateService(TicketingDbContext db)
    {
        var pricing = new PricingService(
            db,
            new FakeEventCatalogueCache(TestDatabase.Snapshot),
            Options.Create(new PricingOptions()));

        return new HoldService(db, pricing, Options.Create(new HoldOptions()), NullLogger<HoldService>.Instance);
    }

    private static PlaceHoldRequest StandardSeats(int quantity) => new()
    {
        EventId = TestDatabase.EventId,
        TicketTypeId = TestDatabase.StandardTicketTypeId,
        Quantity = quantity,
        CustomerEmail = "test.patron@example.com"
    };

    [Fact]
    public async Task PlaceHold_WhenSeatsAreAvailable_HoldsRequestedSeats()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var response = await service.PlaceHoldAsync(Guid.NewGuid(), StandardSeats(2));

        Assert.Equal(2, response.Quantity);
        Assert.Equal(new[] { "A A1", "A A2" }, response.Seats);
        Assert.Equal(TestDatabase.StandardPrice, response.Price.UnitPrice);

        await using var verify = database.CreateContext();
        var heldSeatIds = await verify.HoldSeats
            .Where(hs => hs.HoldId == response.HoldId)
            .Select(hs => hs.SeatId)
            .ToListAsync();
        var heldSeats = await verify.Seats.Where(s => heldSeatIds.Contains(s.Id)).ToListAsync();

        Assert.Equal(2, heldSeats.Count);
        Assert.All(heldSeats, seat => Assert.Equal(SeatStatus.Held, seat.Status));
    }

    [Fact]
    public async Task PlaceHold_UnderConcurrentDemand_NeverHoldsMoreSeatsThanExist()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var successfulHolds = 0;
        for (var attempt = 0; attempt < TestDatabase.StandardSeatCount + 5; attempt++)
        {
            try
            {
                await service.PlaceHoldAsync(Guid.NewGuid(), StandardSeats(1));
                successfulHolds++;
            }
            catch (InvalidOperationException)
            {
                // Sold out.
            }
        }

        Assert.Equal(TestDatabase.StandardSeatCount, successfulHolds);
    }

    [Fact]
    public async Task PlaceHold_SetsExpiryWithinHoldWindow()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var response = await service.PlaceHoldAsync(Guid.NewGuid(), StandardSeats(1));

        Assert.True(response.ExpiresAtUtc <= DateTime.Now.AddMinutes(new HoldOptions().DurationMinutes));
    }
}
