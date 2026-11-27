using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using PrinzipPriceWatcher.Application.Interfaces;
using PrinzipPriceWatcher.Infrastructure.Persistence;

namespace PrinzipPriceWatcher.Tests.Infrastructure;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"ppw-tests-{Guid.NewGuid():N}.db");

    public decimal? MockPrice { get; set; } = 4_500_000m;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<AppDbContext>));
            services.RemoveAll(typeof(AppDbContext));

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite($"Data Source={_dbPath}"));

            services.RemoveAll<IPriceProvider>();
            services.AddSingleton<IPriceProvider>(new StubPriceProvider(() => MockPrice));

            services.RemoveAll<IHostedService>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        try
        {
            if (File.Exists(_dbPath))
            {
                File.Delete(_dbPath);
            }
        }
        catch
        {
            // best-effort cleanup of temp sqlite file
        }
    }

    private sealed class StubPriceProvider(Func<decimal?> priceFactory) : IPriceProvider
    {
        public Task<decimal?> GetPriceAsync(string url, CancellationToken cancellationToken) =>
            Task.FromResult(priceFactory());
    }
}
