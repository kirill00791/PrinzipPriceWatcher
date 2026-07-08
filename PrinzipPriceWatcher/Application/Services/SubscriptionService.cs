using Microsoft.EntityFrameworkCore;
using PrinzipPriceWatcher.Application.Dtos;
using PrinzipPriceWatcher.Application.Interfaces;
using PrinzipPriceWatcher.Domain.Entities;
using PrinzipPriceWatcher.Infrastructure.Persistence;

namespace PrinzipPriceWatcher.Application.Services;

/// <summary>
/// Реализация операций подписки: валидация URL, сохранение в БД, получение начальной цены.
/// </summary>
public class SubscriptionService(
    AppDbContext dbContext,
    IPriceProvider priceProvider) : ISubscriptionService
{
    public async Task<SubscriptionResponse> CreateAsync(
        CreateSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedUrl = NormalizeUrl(request.Url);
        ValidatePrinzipUrl(normalizedUrl);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var existing = await dbContext.Subscriptions
            .FirstOrDefaultAsync(
                s => s.Url == normalizedUrl && s.Email == normalizedEmail,
                cancellationToken);

        if (existing is not null)
        {
            return Map(existing);
        }

        var price = await priceProvider.GetPriceAsync(normalizedUrl, cancellationToken);

        var subscription = new Subscription
        {
            Id = Guid.NewGuid(),
            Url = normalizedUrl,
            Email = normalizedEmail,
            LastKnownPrice = price,
            LastCheckedAt = price.HasValue ? DateTimeOffset.UtcNow : null,
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.Subscriptions.Add(subscription);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Map(subscription);
    }

    public async Task<IReadOnlyList<PriceListItem>> GetPricesAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Subscriptions
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .Select(s => new PriceListItem(
                s.Id,
                s.Url,
                s.Email,
                s.LastKnownPrice,
                s.LastCheckedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<SubscriptionResponse> SetTestPriceAsync(
        Guid id,
        decimal price,
        CancellationToken cancellationToken)
    {
        var subscription = await dbContext.Subscriptions
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Subscription '{id}' was not found.");

        subscription.LastKnownPrice = price;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Map(subscription);
    }

    private static SubscriptionResponse Map(Subscription subscription) =>
        new(
            subscription.Id,
            subscription.Url,
            subscription.Email,
            subscription.LastKnownPrice,
            subscription.CreatedAt);

    private static string NormalizeUrl(string url)
    {
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            throw new ArgumentException("Invalid apartment URL.");
        }

        return uri.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/";
    }

    private static void ValidatePrinzipUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            throw new ArgumentException("Invalid apartment URL.");
        }

        if (!uri.Host.Equals("prinzip.su", StringComparison.OrdinalIgnoreCase)
            && !uri.Host.Equals("www.prinzip.su", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("URL must point to prinzip.su.");
        }

        if (!uri.AbsolutePath.Contains("/flats/", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("URL must be an apartment listing on prinzip.su.");
        }
    }
}
