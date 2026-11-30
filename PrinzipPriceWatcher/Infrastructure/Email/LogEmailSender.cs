using PrinzipPriceWatcher.Application.Interfaces;

namespace PrinzipPriceWatcher.Infrastructure.Email;

/// <summary>
/// Заглушка для локальной разработки: пишет содержимое письма в лог вместо SMTP.
/// </summary>
public class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendPriceChangedAsync(
        string email,
        string url,
        decimal oldPrice,
        decimal newPrice,
        CancellationToken cancellationToken)
    {
        var delta = newPrice - oldPrice;

        logger.LogInformation(
            "Price change email to {Email}. Url: {Url}. Old: {OldPrice}. New: {NewPrice}. Delta: {Delta}",
            email,
            url,
            oldPrice,
            newPrice,
            delta);

        return Task.CompletedTask;
    }
}
