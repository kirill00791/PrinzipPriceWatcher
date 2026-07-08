using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PrinzipPriceWatcher.Application.Interfaces;
using PrinzipPriceWatcher.Infrastructure.Options;
using PrinzipPriceWatcher.Infrastructure.Persistence;

namespace PrinzipPriceWatcher.Infrastructure.Background;

/// <summary>
/// Периодически проверяет цены по подпискам и отправляет email при изменении.
/// </summary>
public class PriceWatchWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<PriceWatchOptions> options,
    ILogger<PriceWatchWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(10, options.Value.IntervalSeconds));
        logger.LogInformation("Price watch worker started. Interval: {IntervalSeconds}s", interval.TotalSeconds);

        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await CheckSubscriptionsAsync(stoppingToken);
        }
    }

    private async Task CheckSubscriptionsAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var priceProvider = scope.ServiceProvider.GetRequiredService<IPriceProvider>();
        var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        var subscriptions = await dbContext.Subscriptions.ToListAsync(cancellationToken);

        foreach (var subscription in subscriptions)
        {
            try
            {
                var currentPrice = await priceProvider.GetPriceAsync(subscription.Url, cancellationToken);
                subscription.LastCheckedAt = DateTimeOffset.UtcNow;

                if (!currentPrice.HasValue)
                {
                    logger.LogWarning("Could not parse price for subscription {SubscriptionId}", subscription.Id);
                    continue;
                }

                if (subscription.LastKnownPrice.HasValue
                    && subscription.LastKnownPrice.Value != currentPrice.Value)
                {
                    await emailSender.SendPriceChangedAsync(
                        subscription.Email,
                        subscription.Url,
                        subscription.LastKnownPrice.Value,
                        currentPrice.Value,
                        cancellationToken);

                    logger.LogInformation(
                        "Price changed for subscription {SubscriptionId}: {OldPrice} -> {NewPrice}",
                        subscription.Id,
                        subscription.LastKnownPrice.Value,
                        currentPrice.Value);
                }

                subscription.LastKnownPrice = currentPrice.Value;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Failed to check subscription {SubscriptionId}", subscription.Id);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
