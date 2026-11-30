using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using PrinzipPriceWatcher.Application.Interfaces;

namespace PrinzipPriceWatcher.Infrastructure.Parsing;

/// <summary>
/// Парсер цены со страницы prinzip.su.
/// Приоритет: атрибут data-price по id квартиры из URL, затем CSS-класс Card_price, затем текст с ₽.
/// </summary>
public partial class PrinzipPriceProvider(
    IHttpClientFactory httpClientFactory,
    ILogger<PrinzipPriceProvider> logger) : IPriceProvider
{
    private static readonly Regex FlatIdRegex = FlatIdFromUrlRegex();

    public async Task<decimal?> GetPriceAsync(string url, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient("Prinzip");

        HttpResponseMessage response;
        try
        {
            response = await client.GetAsync(url, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "HTTP request failed for {Url}", url);
            return null;
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                logger.LogWarning("Listing not found (404) for {Url}", url);
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Unexpected HTTP {StatusCode} for {Url}",
                    (int)response.StatusCode,
                    url);
                return null;
            }

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            var document = new HtmlDocument();
            document.LoadHtml(html);

            if (TryGetPriceByFlatId(document, url, out var priceFromAttribute))
            {
                return priceFromAttribute;
            }

            if (TryGetPriceFromCard(document, out var priceFromCard))
            {
                return priceFromCard;
            }

            if (TryGetPriceFromText(document, out var priceFromText))
            {
                return priceFromText;
            }

            logger.LogDebug("Price markers not found in HTML for {Url}", url);
            return null;
        }
    }

    private static bool TryGetPriceByFlatId(HtmlDocument document, string url, out decimal price)
    {
        price = default;

        var match = FlatIdRegex.Match(url);
        if (!match.Success)
        {
            return false;
        }

        var flatId = match.Groups["id"].Value;
        var node = document.DocumentNode.SelectSingleNode($"//*[@data-flat-id='{flatId}']");
        var priceAttribute = node?.GetAttributeValue("data-price", null);

        return TryParsePrice(priceAttribute, out price);
    }

    private static bool TryGetPriceFromCard(HtmlDocument document, out decimal price)
    {
        price = default;

        var node = document.DocumentNode.SelectSingleNode(
            "//*[contains(@class,'Card_price') and not(contains(@class,'Card_price__old'))]");

        return node is not null && TryParsePrice(node.InnerText, out price);
    }

    private static bool TryGetPriceFromText(HtmlDocument document, out decimal price)
    {
        price = default;

        var text = document.DocumentNode.InnerText;
        var match = PriceWithRubleRegex().Match(text);

        return match.Success && TryParsePrice(match.Groups["price"].Value, out price);
    }

    private static bool TryParsePrice(string? rawValue, out decimal price)
    {
        price = default;

        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return false;
        }

        var normalized = rawValue
            .Replace("\u00a0", string.Empty)
            .Replace(" ", string.Empty)
            .Replace("₽", string.Empty)
            .Trim();

        if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
        {
            return true;
        }

        var digits = new string(normalized.Where(c => char.IsDigit(c) || c == '.' || c == ',').ToArray())
            .Replace(',', '.');

        return decimal.TryParse(digits, NumberStyles.Number, CultureInfo.InvariantCulture, out price);
    }

    [GeneratedRegex(@"/flats/[^/]+/(?<id>\d+)/?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FlatIdFromUrlRegex();

    [GeneratedRegex(@"(?<price>\d[\d\s\u00a0]{4,})\s*₽", RegexOptions.CultureInvariant)]
    private static partial Regex PriceWithRubleRegex();
}
