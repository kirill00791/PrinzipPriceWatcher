using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using PrinzipPriceWatcher.Application.Dtos;
using PrinzipPriceWatcher.Tests.Infrastructure;

namespace PrinzipPriceWatcher.Tests;

public class SubscriptionsApiTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public SubscriptionsApiTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Create_returns_201_with_full_email()
    {
        var response = await CreateSubscriptionAsync("user@example.com");

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<SubscriptionResponse>();
        body.Should().NotBeNull();
        body!.Email.Should().Be("user@example.com");
        body.LastKnownPrice.Should().Be(4_500_000m);
        response.Headers.Location.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_duplicate_is_idempotent()
    {
        var first = await CreateSubscriptionAsync("dup@example.com");
        var firstBody = await first.Content.ReadFromJsonAsync<SubscriptionResponse>();

        var second = await CreateSubscriptionAsync("dup@example.com");
        var secondBody = await second.Content.ReadFromJsonAsync<SubscriptionResponse>();

        second.StatusCode.Should().Be(HttpStatusCode.Created);
        secondBody!.Id.Should().Be(firstBody!.Id);
    }

    [Fact]
    public async Task GetPrices_masks_email()
    {
        await CreateSubscriptionAsync("secret@example.com");

        var response = await _client.GetAsync("/api/subscriptions/prices");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await response.Content.ReadFromJsonAsync<List<PriceListItem>>();
        items.Should().Contain(i => i.Email == "s***@example.com");
        items.Should().NotContain(i => i.Email == "secret@example.com");
    }

    [Fact]
    public async Task GetById_masks_email()
    {
        var created = await (await CreateSubscriptionAsync("owner@example.com"))
            .Content.ReadFromJsonAsync<SubscriptionResponse>();

        var response = await _client.GetAsync($"/api/subscriptions/{created!.Id}");
        var body = await response.Content.ReadFromJsonAsync<SubscriptionResponse>();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body!.Email.Should().Be("o***@example.com");
    }

    [Fact]
    public async Task Create_rejects_http_url()
    {
        var response = await _client.PostAsJsonAsync("/api/subscriptions", new CreateSubscriptionRequest
        {
            Url = "http://prinzip.su/flats/demo/1/",
            Email = "user@example.com"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task TestPrice_works_in_development()
    {
        var created = await (await CreateSubscriptionAsync("test@example.com"))
            .Content.ReadFromJsonAsync<SubscriptionResponse>();

        var response = await _client.PostAsJsonAsync(
            $"/api/subscriptions/{created!.Id}/test-price",
            new SetTestPriceRequest { Price = 1_000_000m });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SubscriptionResponse>();
        body!.LastKnownPrice.Should().Be(1_000_000m);
    }

    [Fact]
    public async Task TestPrice_returns_404_outside_development()
    {
        await using var productionFactory = new ProductionTestWebApplicationFactory();
        var client = productionFactory.CreateClient();

        var create = await client.PostAsJsonAsync("/api/subscriptions", new CreateSubscriptionRequest
        {
            Url = "https://prinzip.su/flats/shartashpark/65180/",
            Email = "prod@example.com"
        });
        var created = await create.Content.ReadFromJsonAsync<SubscriptionResponse>();

        var response = await client.PostAsJsonAsync(
            $"/api/subscriptions/{created!.Id}/test-price",
            new SetTestPriceRequest { Price = 1_000_000m });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_removes_subscription()
    {
        var created = await (await CreateSubscriptionAsync("delete-me@example.com"))
            .Content.ReadFromJsonAsync<SubscriptionResponse>();

        var deleteResponse = await _client.DeleteAsync($"/api/subscriptions/{created!.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getResponse = await _client.GetAsync($"/api/subscriptions/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_unknown_id_returns_404()
    {
        var response = await _client.DeleteAsync($"/api/subscriptions/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Health_returns_healthy()
    {
        var response = await _client.GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private Task<HttpResponseMessage> CreateSubscriptionAsync(string email) =>
        _client.PostAsJsonAsync("/api/subscriptions", new CreateSubscriptionRequest
        {
            Url = "https://prinzip.su/flats/shartashpark/65180/",
            Email = email
        });
}

/// <summary>
/// Factory with Production environment to verify Development-only endpoints.
/// </summary>
file class ProductionTestWebApplicationFactory : TestWebApplicationFactory
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting(WebHostDefaults.EnvironmentKey, "Production");
    }
}
