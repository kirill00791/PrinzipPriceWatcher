# PrinzipPriceWatcher

[![CI](https://github.com/kirill00791/PrinzipPriceWatcher/actions/workflows/ci.yml/badge.svg)](https://github.com/kirill00791/PrinzipPriceWatcher/actions/workflows/ci.yml)

> **Demo / pet project** for a resume portfolio — local personal use, not a production SaaS.
> Monitors apartment listing prices on [prinzip.su](https://prinzip.su) for personal notifications only. Respect the site’s terms of use; default poll interval is polite (5 minutes + delay between requests).

Web API: subscribe to a flat URL, store subscriptions in SQLite, check prices with a background worker, send email (or log) when the price changes.

## Stack

- .NET 8 / ASP.NET Core Web API
- EF Core + SQLite
- BackgroundService worker with cycle summary logging
- HtmlAgilityPack scraping + `HttpClient` resilience (retries)
- MailKit SMTP
- xUnit tests + GitHub Actions CI
- Docker (non-root)

## Requirements

**Docker (recommended):**
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)

**Local development:**
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 (17.8+) with ASP.NET workload, or CLI

## Run

### Docker

```bash
docker compose up --build
```

| | |
| --- | --- |
| API | `http://localhost:8080` |
| Health | `http://localhost:8080/health` |
| Swagger | disabled in Production (compose) |
| DB | SQLite volume `data` → `/app/data/subscriptions.db` |
| Email | `Log` mode (no real SMTP) |
| Interval | 300s, 1s delay between listing requests |

Logs: `docker compose logs -f api`

### Visual Studio / CLI

```bash
cd PrinzipPriceWatcher
dotnet run
```

- API: `http://localhost:5108`
- Swagger (Development only): `http://localhost:5108/swagger`
- Worker interval: 30s in Development

```bash
dotnet test
```

## API

### POST `/api/subscriptions`

Create a subscription (rate-limited). Response includes the full email you submitted.

```json
{
  "url": "https://prinzip.su/flats/shartashpark/65180/",
  "email": "user@example.com"
}
```

- URL must be **HTTPS** on `prinzip.su` / `www.prinzip.su` with `/flats/` in the path.
- Same URL + email returns the existing subscription (idempotent).

### GET `/api/subscriptions/{id}`

Subscription by id. **Email is masked** (`u***@example.com`).

### GET `/api/subscriptions/prices`

All subscriptions with last known price. **Emails are masked**.

### DELETE `/api/subscriptions/{id}`

Removes a subscription. `204` on success, `404` if not found.

### POST `/api/subscriptions/{id}/test-price`

**Development only** (404 in Production). Mutates stored price so the next worker cycle can trigger a notification.

```json
{ "price": 5000000 }
```

### GET `/health`

Liveness / DB health check.

## Demo scenario (local Development)

```bash
curl -X POST http://localhost:5108/api/subscriptions \
  -H "Content-Type: application/json" \
  -d "{\"url\":\"https://prinzip.su/flats/shartashpark/65180/\",\"email\":\"test@example.com\"}"

curl -X POST http://localhost:5108/api/subscriptions/{id}/test-price \
  -H "Content-Type: application/json" \
  -d "{\"price\":5000000}"
```

## Email

Default `Email:Mode = Log` — no real mail; notification text goes to logs.

### SMTP

Use User Secrets or environment variables (never commit passwords):

```bash
Email__Mode=Smtp
Email__SmtpHost=smtp.example.com
Email__SmtpPort=587
Email__UseSsl=true
Email__Username=your-login@example.com
Email__Password=your-app-password
```

Visual Studio: project → *Manage User Secrets*.

## Configuration

| Variable | Default | Notes |
| --- | --- | --- |
| `ConnectionStrings__Default` | `Data Source=data/subscriptions.db` | SQLite |
| `Email__Mode` | `Log` | `Log` or `Smtp` |
| `Email__SmtpHost` / `Port` / `UseSsl` | localhost / 1025 / false | |
| `Email__Username` / `Password` | unset | secrets only |
| `PriceWatch__IntervalSeconds` | `300` (Dev: `30`) | min effective 10 |
| `PriceWatch__DelayBetweenRequestsMs` | `1000` | politeness between URLs |

## Project layout

```
Domain/          — entities
Application/     — interfaces, DTOs, services (no EF)
Infrastructure/  — EF, parsing, email, worker
Api/             — controllers, filters, exception handling
```

## License

MIT — see [LICENSE](LICENSE).
