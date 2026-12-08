using Microsoft.Extensions.Options;
using TEGCodeReview.Data;
using TEGCodeReview.Models;
using TEGCodeReview.Services;

namespace TEGCodeReview.Tests;

public class PricingServiceTests
{
    private static PricingService CreateService(TicketingDbContext db) => new(
        db,
        new FakeEventCatalogueCache(TestDatabase.Snapshot),
        Options.Create(new PricingOptions { BookingFeePerTicket = 6.95m }));

    [Fact]
    public async Task PriceHold_AddsBookingFeePerTicketAndGst()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var price = service.PriceHold(TestDatabase.EventId, TestDatabase.StandardTicketTypeId, quantity: 2);

        Assert.Equal(TestDatabase.StandardPrice, price.UnitPrice);
        Assert.Equal(213.70m, price.Total);
        Assert.Equal(19.43m, price.GstIncluded);
        Assert.Equal("AUD", price.Currency);
    }

    [Fact]
    public async Task PriceHold_WithValidPromoCode_AppliesPercentageDiscount()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var db = database.CreateContext();
        db.DiscountRules.Add(new DiscountRule
        {
            Code = "FANCLUB20",
            PercentOff = 20m,
            EventId = TestDatabase.EventId,
            ValidFromUtc = DateTime.UtcNow.AddDays(-30),
            ValidToUtc = DateTime.UtcNow.AddDays(30),
            IsActive = true
        });
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var promotion = await service.FindPromotionAsync("fanclub20");
        var price = service.PriceHold(TestDatabase.EventId, TestDatabase.StandardTicketTypeId, quantity: 1, promotion);

        Assert.Equal(19.98m, price.DiscountPerTicket);
        Assert.Equal(86.87m, price.Total);
    }

    [Fact]
    public async Task PriceHold_ForUnknownTicketType_Throws()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        Assert.Throws<KeyNotFoundException>(() => service.PriceHold(TestDatabase.EventId, ticketTypeId: 99, quantity: 1));
    }
}
