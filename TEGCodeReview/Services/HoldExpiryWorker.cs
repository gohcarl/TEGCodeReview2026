using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TEGCodeReview.Data;
using TEGCodeReview.Models;

namespace TEGCodeReview.Services;

/// <summary>
/// Periodically releases holds that have passed their expiry so the inventory goes back on sale.
/// </summary>
public sealed class HoldExpiryWorker : IHostedService, IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<HoldExpiryWorker> _logger;
    private readonly TimeSpan _interval;
    private Timer? _timer;

    public HoldExpiryWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<HoldOptions> options,
        ILogger<HoldExpiryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _interval = TimeSpan.FromSeconds(options.Value.SweepIntervalSeconds);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Hold expiry worker started; sweeping every {Interval}", _interval);
        _timer = new Timer(async _ => await ReleaseExpiredHoldsAsync(), null, _interval, _interval);
        return Task.CompletedTask;
    }

    private async Task ReleaseExpiredHoldsAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TicketingDbContext>();
        var now = DateTime.UtcNow;

        var released = await db.Holds
            .Where(h => h.Status == HoldStatus.Active && h.ExpiresAtUtc <= now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(h => h.Status, HoldStatus.Expired));

        if (released > 0)
        {
            _logger.LogInformation("Released {Count} expired holds", released);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _timer?.Change(Timeout.Infinite, 0);
        return Task.CompletedTask;
    }

    public void Dispose() => _timer?.Dispose();
}
