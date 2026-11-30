using PrinzipPriceWatcher.Application.Dtos;

namespace PrinzipPriceWatcher.Application.Interfaces;

/// <summary>
/// Операции с подписками на изменение цены квартиры.
/// </summary>
public interface ISubscriptionService
{
    /// <summary>
    /// Создаёт подписку или возвращает существующую (Url + Email).
    /// При создании запрашивает текущую цену с prinzip.su.
    /// </summary>
    Task<SubscriptionResponse> CreateAsync(CreateSubscriptionRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает подписку по id (email маскирован).
    /// </summary>
    Task<SubscriptionResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает последние известные цены по всем подпискам (email маскирован).
    /// </summary>
    Task<IReadOnlyList<PriceListItem>> GetPricesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет подписку по id.
    /// </summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Устанавливает тестовую цену в подписке для проверки worker и email-уведомлений.
    /// </summary>
    Task<SubscriptionResponse> SetTestPriceAsync(Guid id, decimal price, CancellationToken cancellationToken);
}
