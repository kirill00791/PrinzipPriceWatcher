using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using PrinzipPriceWatcher.Application.Interfaces;
using PrinzipPriceWatcher.Infrastructure.Options;

namespace PrinzipPriceWatcher.Infrastructure.Email;

/// <summary>
/// Отправка уведомлений через SMTP (MailKit).
/// </summary>
public class SmtpEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    private static readonly TimeSpan SmtpTimeout = TimeSpan.FromSeconds(15);

    private readonly EmailOptions _options = options.Value;

    public async Task SendPriceChangedAsync(
        string email,
        string url,
        decimal oldPrice,
        decimal newPrice,
        CancellationToken cancellationToken)
    {
        var message = BuildMessage(email, url, oldPrice, newPrice);

        using var client = new SmtpClient { Timeout = (int)SmtpTimeout.TotalMilliseconds };
        await client.ConnectAsync(
            _options.SmtpHost,
            _options.SmtpPort,
            _options.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            await client.AuthenticateAsync(_options.Username, _options.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    private MimeMessage BuildMessage(string email, string url, decimal oldPrice, decimal newPrice)
    {
        var delta = newPrice - oldPrice;
        var direction = delta < 0 ? "снижение" : "повышение";

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = $"Prinzip: {direction} цены ({Math.Abs(delta):N0} ₽)";

        message.Body = new TextPart("plain")
        {
            Text =
                $"Цена изменилась для объявления:\n{url}\n\n" +
                $"Старая цена: {oldPrice:N0} ₽\n" +
                $"Новая цена: {newPrice:N0} ₽\n" +
                $"Изменение: {delta:+#;-#;0} ₽"
        };

        return message;
    }
}
