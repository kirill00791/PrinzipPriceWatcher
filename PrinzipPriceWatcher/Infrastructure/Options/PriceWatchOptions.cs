namespace PrinzipPriceWatcher.Infrastructure.Options;

public class PriceWatchOptions
{
    public const string SectionName = "PriceWatch";

    public int IntervalSeconds { get; set; } = 300;
}
