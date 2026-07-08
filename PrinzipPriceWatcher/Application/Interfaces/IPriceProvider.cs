namespace PrinzipPriceWatcher.Application.Interfaces;

/// <summary>
/// Получение актуальной цены квартиры со страницы объявления prinzip.su.
/// </summary>
public interface IPriceProvider
{
    /// <summary>
    /// Загружает страницу и извлекает цену. Возвращает null, если цену определить не удалось.
    /// </summary>
    Task<decimal?> GetPriceAsync(string url, CancellationToken cancellationToken);
}
