using Microsoft.EntityFrameworkCore;
using TEGCodeReview.Models;

namespace TEGCodeReview.Data;

public class TicketingDbContext : DbContext
{
    public TicketingDbContext(DbContextOptions<TicketingDbContext> options)
        : base(options)
    {
    }

    public DbSet<Event> Events => Set<Event>();

    public DbSet<TicketType> TicketTypes => Set<TicketType>();

    public DbSet<Seat> Seats => Set<Seat>();

    public DbSet<Basket> Baskets => Set<Basket>();

    public DbSet<Hold> Holds => Set<Hold>();

    public DbSet<HoldSeat> HoldSeats => Set<HoldSeat>();

    public DbSet<DiscountRule> DiscountRules => Set<DiscountRule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasMany(e => e.TicketTypes)
                .WithOne(t => t.Event)
                .HasForeignKey(t => t.EventId);
        });

        modelBuilder.Entity<Seat>(entity =>
        {
            entity.HasIndex(s => new { s.EventId, s.TicketTypeId, s.Status });
            entity.HasOne<Event>().WithMany().HasForeignKey(s => s.EventId);
            entity.HasOne<TicketType>().WithMany().HasForeignKey(s => s.TicketTypeId);
        });

        modelBuilder.Entity<Basket>()
            .HasMany(b => b.Holds)
            .WithOne()
            .HasForeignKey(h => h.BasketId);

        modelBuilder.Entity<Hold>()
            .HasIndex(h => new { h.Status, h.ExpiresAtUtc });

        modelBuilder.Entity<HoldSeat>(entity =>
        {
            entity.HasKey(hs => new { hs.HoldId, hs.SeatId });
            entity.HasOne<Hold>().WithMany().HasForeignKey(hs => hs.HoldId);
            entity.HasOne(hs => hs.Seat).WithMany().HasForeignKey(hs => hs.SeatId);
        });

        modelBuilder.Entity<DiscountRule>()
            .HasIndex(d => d.Code)
            .IsUnique();
    }
}
