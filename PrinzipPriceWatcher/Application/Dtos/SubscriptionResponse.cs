namespace PrinzipPriceWatcher.Application.Dtos;

public record SubscriptionResponse(
    Guid Id,
    string Url,
    string Email,
    decimal? LastKnownPrice,
    DateTimeOffset CreatedAt);
