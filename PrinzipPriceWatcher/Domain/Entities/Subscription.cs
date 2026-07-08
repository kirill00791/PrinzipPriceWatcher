namespace PrinzipPriceWatcher.Domain.Entities;

/// <summary>
/// Подписка пользователя на отслеживание цены конкретного объявления.
/// </summary>
public class Subscription
{
    public Guid Id { get; set; }

    /// <summary>URL страницы квартиры на prinzip.su.</summary>
    public required string Url { get; set; }

    /// <summary>Email для уведомлений.</summary>
    public required string Email { get; set; }

    /// <summary>Последняя известная цена (из сайта или test-price).</summary>
    public decimal? LastKnownPrice { get; set; }

    /// <summary>Время последней проверки worker'ом.</summary>
    public DateTimeOffset? LastCheckedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
