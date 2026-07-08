namespace PrinzipPriceWatcher.Application.Dtos;

public record PriceListItem(
    Guid SubscriptionId,
    string Url,
    string Email,
    decimal? LastKnownPrice,
    DateTimeOffset? LastCheckedAt);
