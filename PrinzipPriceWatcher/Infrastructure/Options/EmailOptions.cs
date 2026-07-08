namespace PrinzipPriceWatcher.Infrastructure.Options;

public class EmailOptions
{
    public const string SectionName = "Email";

    public string Mode { get; set; } = "Log";

    public string FromAddress { get; set; } = "noreply@prinzip-price-watcher.local";

    public string FromName { get; set; } = "Prinzip Price Watcher";

    public string SmtpHost { get; set; } = "localhost";

    public int SmtpPort { get; set; } = 1025;

    public bool UseSsl { get; set; }

    public string? Username { get; set; }

    public string? Password { get; set; }
}
