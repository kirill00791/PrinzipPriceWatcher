using Microsoft.EntityFrameworkCore;
using PrinzipPriceWatcher.Application.Interfaces;
using PrinzipPriceWatcher.Application.Services;
using PrinzipPriceWatcher.Infrastructure.Background;
using PrinzipPriceWatcher.Infrastructure.Email;
using PrinzipPriceWatcher.Infrastructure.Options;
using PrinzipPriceWatcher.Infrastructure.Parsing;
using PrinzipPriceWatcher.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.Configure<PriceWatchOptions>(builder.Configuration.GetSection(PriceWatchOptions.SectionName));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddHttpClient("Prinzip", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "PrinzipPriceWatcher/1.0 (price monitoring service)");
});

builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
builder.Services.AddSingleton<IPriceProvider, PrinzipPriceProvider>();

var emailMode = builder.Configuration.GetValue<string>($"{EmailOptions.SectionName}:Mode") ?? "Log";
if (emailMode.Equals("Smtp", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
}
else
{
    builder.Services.AddSingleton<IEmailSender, LogEmailSender>();
}

builder.Services.AddHostedService<PriceWatchWorker>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();
