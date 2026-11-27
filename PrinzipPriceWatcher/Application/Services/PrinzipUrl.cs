namespace PrinzipPriceWatcher.Application.Services;

/// <summary>
/// Нормализация и валидация URL объявлений prinzip.su.
/// </summary>
public static class PrinzipUrl
{
    public static string Normalize(string url)
    {
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            throw new ArgumentException("Invalid apartment URL.");
        }

        return uri.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/";
    }

    public static void Validate(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            throw new ArgumentException("Invalid apartment URL.");
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("URL must use HTTPS.");
        }

        if (!uri.Host.Equals("prinzip.su", StringComparison.OrdinalIgnoreCase)
            && !uri.Host.Equals("www.prinzip.su", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("URL must point to prinzip.su.");
        }

        if (!uri.AbsolutePath.Contains("/flats/", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("URL must be an apartment listing on prinzip.su.");
        }
    }
}
