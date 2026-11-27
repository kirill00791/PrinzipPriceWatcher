namespace PrinzipPriceWatcher.Application.Services;

/// <summary>
/// Маскирование email для публичных API-ответов.
/// </summary>
public static class EmailMasker
{
    public static string Mask(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }

        var at = email.IndexOf('@');
        if (at <= 0 || at == email.Length - 1)
        {
            return "***";
        }

        var local = email[..at];
        var domain = email[(at + 1)..];
        var visible = local[0];
        return $"{visible}***@{domain}";
    }
}
