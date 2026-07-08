# PrinzipPriceWatcher

Web API для подписки на изменение цены квартиры на [prinzip.su](https://prinzip.su). Подписки хранятся в SQLite, цены проверяются фоновым worker'ом, при изменении отправляется email.

## Требования

**Для запуска в Docker (основной способ):**
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)

**Для локальной разработки:**
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 (17.8+) с workload «ASP.NET и веб-разработка»

## Запуск

### Docker (основной способ)

Для развертывания достаточно Docker Desktop - .NET SDK на машине не нужен.

```bash
docker compose up --build
```

- API: `http://localhost:8080`
- Swagger: `http://localhost:8080/swagger`
- Остановка: `Ctrl+C`, затем при необходимости `docker compose down`

Параметры по умолчанию заданы в `docker-compose.yml`:

| Параметр | Значение |
| --- | --- |
| Порт | `8080` |
| БД | SQLite в volume `data` (`/app/data/subscriptions.db`) |
| `Email__Mode` | `Log` (уведомления в лог контейнера) |
| `PriceWatch__IntervalSeconds` | `300` |

Логи: `docker compose logs -f api`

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

Swagger: `http://localhost:5108/swagger`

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

## Проверка сценария (Docker)

После `docker compose up --build`:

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

## Email-уведомления

По умолчанию `Email:Mode = "Log"` — **реальные письма не отправляются**. Содержимое уведомления пишется в лог приложения. Это удобно для проверки логики без настройки почты:

- **Visual Studio 2022** — окно *View → Output*, источник `PrinzipPriceWatcher`
- **CLI / Docker** — `docker compose logs -f api` или консоль `dotnet run`

Пример записи в логе:

```
Price change email to user@example.com. Url: https://prinzip.su/... Old price: 5000000. New price: 4454000
```

### Реальная отправка (SMTP)

Если указать рабочие SMTP-учётные данные и переключить режим на `Smtp`, письмо **придёт на email из подписки**.

В `appsettings.json`:

```json
"Email": {
  "Mode": "Smtp",
  "FromAddress": "noreply@example.com",
  "FromName": "Prinzip Price Watcher",
  "SmtpHost": "smtp.example.com",
  "SmtpPort": 587,
  "UseSsl": true
}
```

Логин и пароль лучше не хранить в репозитории. В Visual Studio: ПКМ по проекту → *Manage User Secrets*:

```json
{
  "Email": {
    "Mode": "Smtp",
    "Username": "your-login@example.com",
    "Password": "your-app-password"
  }
}
```

User Secrets перекрывают `appsettings.json`. После изменений — перезапуск приложения.

Через переменные окружения (Docker):

```bash
Email__Mode=Smtp
Email__SmtpHost=smtp.example.com
Email__SmtpPort=587
Email__UseSsl=true
Email__Username=your-login@example.com
Email__Password=your-app-password
```

## Переменные окружения

Параметры из `appsettings.json` можно переопределить через переменные окружения.  
В Docker и .NET используется двойное подчёркивание `__` вместо вложенных секций (`Email:SmtpHost` → `Email__SmtpHost`).

### База данных

| Переменная | Описание | По умолчанию |
| --- | --- | --- |
| `ConnectionStrings__Default` | Путь к файлу SQLite | `Data Source=data/subscriptions.db` |

### Email

| Переменная | Описание | По умолчанию |
| --- | --- | --- |
| `Email__Mode` | Режим отправки: `Log` (в лог) или `Smtp` (реальная почта) | `Log` |
| `Email__FromAddress` | Адрес отправителя | `noreply@prinzip-price-watcher.local` |
| `Email__FromName` | Имя отправителя | `Prinzip Price Watcher` |
| `Email__SmtpHost` | SMTP-сервер | `localhost` |
| `Email__SmtpPort` | Порт SMTP | `1025` |
| `Email__UseSsl` | Использовать TLS | `false` |
| `Email__Username` | Логин SMTP | не задан |
| `Email__Password` | Пароль SMTP | не задан |

### Мониторинг цен

| Переменная | Описание | По умолчанию |
| --- | --- | --- |
| `PriceWatch__IntervalSeconds` | Интервал проверки цен, секунды | `300` (в Development — `30`) |

## Структура

```
Domain/          — сущности
Application/     — интерфейсы, DTO, бизнес-логика
Infrastructure/  — БД, парсинг, email, фоновый worker
Api/             — HTTP-контроллеры
```

