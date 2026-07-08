# PrinzipPriceWatcher

Web API для подписки на изменение цены квартиры на [prinzip.su](https://prinzip.su). Подписки хранятся в SQLite, цены проверяются фоновым worker'ом, при изменении отправляется email.

## Требования

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 (17.8+) с workload «ASP.NET и веб-разработка»
- Docker Desktop — для контейнерного запуска

## Запуск

### Visual Studio 2022

1. Открыть `PrinzipPriceWatcher.sln`
2. Профиль запуска: **http**
3. **F5** → Swagger: `http://localhost:5108/swagger`

Для HTTP-запросов из IDE можно использовать `PrinzipPriceWatcher/PrinzipPriceWatcher.http`.

### CLI

```bash
cd PrinzipPriceWatcher
dotnet run
```

### Docker

```bash
docker compose up --build
```

API: `http://localhost:8080`, Swagger: `http://localhost:8080/swagger`

## API

### POST `/api/subscriptions`

Подписка на изменение цены.

```json
{
  "url": "https://prinzip.su/flats/shartashpark/65180/",
  "email": "user@example.com"
}
```

Ответ `201`: `id`, `url`, `email`, `lastKnownPrice`, `createdAt`.

### GET `/api/subscriptions/prices`

Список подписок с последней известной ценой и ссылкой на объявление.

### POST `/api/subscriptions/{id}/test-price`

Изменяет сохранённую цену для проверки worker и email-уведомлений.

```json
{ "price": 5000000 }
```

Worker на следующем цикле сравнит цену с сайта и отправит уведомление.

## Проверка сценария

```bash
curl -X POST http://localhost:8080/api/subscriptions \
  -H "Content-Type: application/json" \
  -d "{\"url\":\"https://prinzip.su/flats/shartashpark/65180/\",\"email\":\"test@example.com\"}"

curl -X POST http://localhost:8080/api/subscriptions/{id}/test-price \
  -H "Content-Type: application/json" \
  -d "{\"price\":5000000}"

docker compose logs -f api
```

Интервал worker: 300 сек в Docker, 30 сек локально в Development.

## Переменные окружения

| Переменная | Описание | По умолчанию |
|---|---|---|
| `ConnectionStrings__Default` | SQLite | `Data Source=data/subscriptions.db` |
| `Email__Mode` | `Log` или `Smtp` | `Log` |
| `Email__SmtpHost` | SMTP-хост | `localhost` |
| `Email__SmtpPort` | SMTP-порт | `1025` |
| `Email__UseSsl` | TLS | `false` |
| `Email__FromAddress` | Отправитель | `noreply@prinzip-price-watcher.local` |
| `Email__Username` / `Email__Password` | SMTP auth | — |
| `PriceWatch__IntervalSeconds` | Интервал проверки (сек) | `300` |

## Структура

```
Domain/          — сущности
Application/     — интерфейсы, DTO, бизнес-логика
Infrastructure/  — БД, парсинг, email, фоновый worker
Api/             — HTTP-контроллеры
```
