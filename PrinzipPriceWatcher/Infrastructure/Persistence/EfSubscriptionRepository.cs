using Microsoft.EntityFrameworkCore;
using PrinzipPriceWatcher.Application.Interfaces;
using PrinzipPriceWatcher.Domain.Entities;

namespace PrinzipPriceWatcher.Infrastructure.Persistence;

public class EfSubscriptionRepository(AppDbContext dbContext) : ISubscriptionRepository
{
    public Task<Subscription?> FindByUrlAndEmailAsync(
        string url,
        string email,
        CancellationToken cancellationToken) =>
        dbContext.Subscriptions
            .FirstOrDefaultAsync(s => s.Url == url && s.Email == email, cancellationToken);

    public Task<Subscription?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Subscription>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Subscriptions
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Subscription subscription, CancellationToken cancellationToken)
    {
        await dbContext.Subscriptions.AddAsync(subscription, cancellationToken);
    }

    public void Remove(Subscription subscription) =>
        dbContext.Subscriptions.Remove(subscription);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
