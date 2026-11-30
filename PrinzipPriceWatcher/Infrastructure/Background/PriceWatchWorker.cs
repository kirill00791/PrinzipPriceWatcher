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
        var delayBetweenRequests = TimeSpan.FromMilliseconds(
            Math.Max(0, options.Value.DelayBetweenRequestsMs));

        logger.LogInformation(
            "Price watch worker started. Interval: {IntervalSeconds}s, delay between requests: {DelayMs}ms",
            interval.TotalSeconds,
            delayBetweenRequests.TotalMilliseconds);

        await CheckSubscriptionsAsync(delayBetweenRequests, stoppingToken);

        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await CheckSubscriptionsAsync(delayBetweenRequests, stoppingToken);
        }
    }

    private async Task CheckSubscriptionsAsync(
        TimeSpan delayBetweenRequests,
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var priceProvider = scope.ServiceProvider.GetRequiredService<IPriceProvider>();
        var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        var subscriptions = await dbContext.Subscriptions.ToListAsync(cancellationToken);
        var changed = 0;
        var unresolved = 0;
        var failed = 0;

        for (var i = 0; i < subscriptions.Count; i++)
        {
            var subscription = subscriptions[i];

            try
            {
                var currentPrice = await priceProvider.GetPriceAsync(subscription.Url, cancellationToken);
                subscription.LastCheckedAt = DateTimeOffset.UtcNow;

                if (!currentPrice.HasValue)
                {
                    unresolved++;
                    logger.LogWarning("Could not resolve price for subscription {SubscriptionId}", subscription.Id);
                }
                else if (subscription.LastKnownPrice.HasValue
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

                    subscription.LastKnownPrice = currentPrice.Value;
                    changed++;
                }
                else
                {
                    subscription.LastKnownPrice = currentPrice.Value;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failed++;
                logger.LogError(ex, "Failed to check subscription {SubscriptionId}", subscription.Id);
            }

            if (delayBetweenRequests > TimeSpan.Zero && i < subscriptions.Count - 1)
            {
                await Task.Delay(delayBetweenRequests, cancellationToken);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Price check cycle finished. Total: {Total}, changed: {Changed}, unresolved: {Unresolved}, failed: {Failed}",
            subscriptions.Count,
            changed,
            unresolved,
            failed);
    }
}
