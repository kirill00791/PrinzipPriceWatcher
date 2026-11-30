using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using PrinzipPriceWatcher.Infrastructure.Parsing;

namespace PrinzipPriceWatcher.Tests;

public class PrinzipPriceProviderTests
{
    [Fact]
    public async Task GetPriceAsync_reads_data_price_by_flat_id()
    {
        const string html = """
            <html><body>
            <div data-flat-id="65180" data-price="4454000"></div>
            </body></html>
            """;

        var provider = CreateProvider(html);
        var price = await provider.GetPriceAsync(
            "https://prinzip.su/flats/shartashpark/65180/",
            CancellationToken.None);

        price.Should().Be(4_454_000m);
    }

    [Fact]
    public async Task GetPriceAsync_falls_back_to_card_price_class()
    {
        const string html = """
            <html><body>
            <div class="Card_price">5 200 000 ₽</div>
            <div class="Card_price__old">5 500 000 ₽</div>
            </body></html>
            """;

        var provider = CreateProvider(html);
        var price = await provider.GetPriceAsync(
            "https://prinzip.su/flats/demo/1/",
            CancellationToken.None);

        price.Should().Be(5_200_000m);
    }

    [Fact]
    public async Task GetPriceAsync_falls_back_to_ruble_text()
    {
        const string html = """
            <html><body>
            <p>Стоимость квартиры 3 100 000 ₽ с отделкой</p>
            </body></html>
            """;

        var provider = CreateProvider(html);
        var price = await provider.GetPriceAsync(
            "https://prinzip.su/flats/demo/2/",
            CancellationToken.None);

        price.Should().Be(3_100_000m);
    }

    [Fact]
    public async Task GetPriceAsync_returns_null_when_price_missing()
    {
        const string html = "<html><body><p>No price here</p></body></html>";

        var provider = CreateProvider(html);
        var price = await provider.GetPriceAsync(
            "https://prinzip.su/flats/demo/3/",
            CancellationToken.None);

        price.Should().BeNull();
    }

    [Fact]
    public async Task GetPriceAsync_returns_null_on_http_404()
    {
        var provider = CreateProvider("<html></html>", HttpStatusCode.NotFound);

        var price = await provider.GetPriceAsync(
            "https://prinzip.su/flats/demo/gone/999/",
            CancellationToken.None);

        price.Should().BeNull();
    }

    [Fact]
    public async Task GetPriceAsync_returns_null_on_http_request_failure()
    {
        var factory = new StubHttpClientFactory(new FailingHttpMessageHandler());
        var provider = new PrinzipPriceProvider(factory, NullLogger<PrinzipPriceProvider>.Instance);

        var price = await provider.GetPriceAsync(
            "https://prinzip.su/flats/demo/down/1/",
            CancellationToken.None);

        price.Should().BeNull();
    }

    private static PrinzipPriceProvider CreateProvider(
        string html,
        HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var handler = new StubHttpMessageHandler(html, statusCode);
        var factory = new StubHttpClientFactory(handler);
        return new PrinzipPriceProvider(factory, NullLogger<PrinzipPriceProvider>.Instance);
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler) { BaseAddress = new Uri("https://prinzip.su") };
    }

    private sealed class StubHttpMessageHandler(string html, HttpStatusCode statusCode) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(html, Encoding.UTF8, "text/html")
            };
            return Task.FromResult(response);
        }
    }

    private sealed class FailingHttpMessageHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            throw new HttpRequestException("Simulated network failure");
    }
}
