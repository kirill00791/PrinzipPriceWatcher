namespace PrinzipPriceWatcher.Infrastructure.Options;

public class PriceWatchOptions
{
    public const string SectionName = "PriceWatch";

    public int IntervalSeconds { get; set; } = 300;

    /// <summary>
    /// Пауза между HTTP-запросами к сайту внутри одного цикла проверки.
    /// </summary>
    public int DelayBetweenRequestsMs { get; set; } = 1000;
}
