using PrinzipPriceWatcher.Application.Dtos;
using PrinzipPriceWatcher.Application.Interfaces;
using PrinzipPriceWatcher.Domain.Entities;

namespace PrinzipPriceWatcher.Application.Services;

/// <summary>
/// Реализация операций подписки: валидация URL, сохранение, получение начальной цены.
/// </summary>
public class SubscriptionService(
    ISubscriptionRepository repository,
    IPriceProvider priceProvider) : ISubscriptionService
{
    public async Task<SubscriptionResponse> CreateAsync(
        CreateSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedUrl = PrinzipUrl.Normalize(request.Url);
        PrinzipUrl.Validate(normalizedUrl);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var existing = await repository.FindByUrlAndEmailAsync(
            normalizedUrl,
            normalizedEmail,
            cancellationToken);

        if (existing is not null)
        {
            return Map(existing, maskEmail: false);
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

        await repository.AddAsync(subscription, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        return Map(subscription, maskEmail: false);
    }

    public async Task<SubscriptionResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var subscription = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Subscription '{id}' was not found.");

        return Map(subscription, maskEmail: true);
    }

    public async Task<IReadOnlyList<PriceListItem>> GetPricesAsync(CancellationToken cancellationToken)
    {
        var subscriptions = await repository.ListAsync(cancellationToken);

        return subscriptions
            .Select(s => new PriceListItem(
                s.Id,
                s.Url,
                EmailMasker.Mask(s.Email),
                s.LastKnownPrice,
                s.LastCheckedAt))
            .ToList();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var subscription = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Subscription '{id}' was not found.");

        repository.Remove(subscription);
        await repository.SaveChangesAsync(cancellationToken);
    }

    public async Task<SubscriptionResponse> SetTestPriceAsync(
        Guid id,
        decimal price,
        CancellationToken cancellationToken)
    {
        var subscription = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Subscription '{id}' was not found.");

        subscription.LastKnownPrice = price;
        await repository.SaveChangesAsync(cancellationToken);

        return Map(subscription, maskEmail: false);
    }

    private static SubscriptionResponse Map(Subscription subscription, bool maskEmail) =>
        new(
            subscription.Id,
            subscription.Url,
            maskEmail ? EmailMasker.Mask(subscription.Email) : subscription.Email,
            subscription.LastKnownPrice,
            subscription.CreatedAt);
}
