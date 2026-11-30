using PrinzipPriceWatcher.Domain.Entities;

namespace PrinzipPriceWatcher.Application.Interfaces;

/// <summary>
/// Хранение подписок (абстракция над EF Core).
/// </summary>
public interface ISubscriptionRepository
{
    Task<Subscription?> FindByUrlAndEmailAsync(
        string url,
        string email,
        CancellationToken cancellationToken);

    Task<Subscription?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Subscription>> ListAsync(CancellationToken cancellationToken);

    Task AddAsync(Subscription subscription, CancellationToken cancellationToken);

    void Remove(Subscription subscription);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
