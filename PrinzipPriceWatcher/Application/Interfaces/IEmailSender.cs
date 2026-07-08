namespace PrinzipPriceWatcher.Application.Interfaces;

/// <summary>
/// Отправка уведомления об изменении цены.
/// </summary>
public interface IEmailSender
{
    /// <summary>
    /// Уведомляет подписчика о смене цены по указанному объявлению.
    /// </summary>
    Task SendPriceChangedAsync(
        string email,
        string url,
        decimal oldPrice,
        decimal newPrice,
        CancellationToken cancellationToken);
}
