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
        logger.LogInformation(
            "Price change email to {Email}. Url: {Url}. Old price: {OldPrice}. New price: {NewPrice}",
            email,
            url,
            oldPrice,
            newPrice);

        return Task.CompletedTask;
    }
}
