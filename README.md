# Lab 2 — Messenger Implementation (C#)

**Course:** Software Design and Documentation  
**Student:** Mudryi Bohdan, Б-121-24-2-ПІ  
**Variant:** 2 — Message Status Tracking (state machine + client ACKs)

Прототип месенджера за дизайном з Lab 1: компонентна архітектура, черга доставки, Status Service, WebSocket-сповіщення (SignalR).

## Запуск

```bash
cd Lab_2_Messenger
dotnet run
```

API та **веб-UI**: `http://localhost:5050`  
База даних: `messenger.db` (SQLite, дані зберігаються після перезапуску).

### Веб-інтерфейс

1. Відкрийте `http://localhost:5050` у браузері.
2. Створіть профіль (наприклад Alice), у другій вкладці — Bob.
3. Оберіть контакт, надсилайте повідомлення, дивіться статуси `sent` → `delivered` → `read`.
4. Як отримувач — кнопка «Позначити прочитаним» після `delivered`.
5. Індикатор **live** — підключення SignalR для оновлень статусу в реальному часі.

## Структура проєкту

```
Lab_2_Messenger/
├── Models/          # User, Conversation, Message, MessageStatus
├── Storage/         # SQLite + EF Core
├── Services/        # Message, Status, Delivery, Queue
├── Api/             # HTTP controllers
├── Hubs/            # SignalR (WebSocket status updates)
├── Program.cs
├── postman_collection.json
└── README.md

Lab_2_Messenger.Tests/
└── Integration/     # xUnit integration tests
```

## API

| Метод | Шлях | Опис |
|--------|------|------|
| POST | `/users` | Створити користувача |
| POST | `/messages` | Надіслати повідомлення (202 Accepted) |
| GET | `/conversations/{id}/messages` | Історія розмови |
| GET | `/messages/{id}/status` | Поточний статус |
| POST | `/messages/{id}/ack/read` | ACK «прочитано» від отримувача |
| WS | `/hubs/status` | SignalR: `Subscribe(userId)` → `statusUpdate` |

### Приклад надсилання

```json
POST /messages
{
  "senderId": "<userA>",
  "receiverId": "<userB>",
  "text": "Hello"
}
```

### Життєвий цикл статусу (Variant 2)

`created` → `sent` (запис у БД) → `delivered` (Delivery Service + ACK) → `read` (клієнтський ACK)

Додатково: `failed` → `retrying` → `sent` (експоненційний backoff, max 5 спроб).

## Postman

Імпортуйте `postman_collection.json`. Запустіть сервер, виконайте запити по порядку (створення користувачів → повідомлення → історія → статус → read ACK).

## Тести

```bash
dotnet test
```

Інтеграційний сценарій: створення User A/B → відправка → історія → очікування `delivered` → ACK `read`.

## Реалізовані вимоги Lab 2

- Персистентність (SQLite)
- Унікальні `messageId`, `senderId`, `timestamp`
- Обробка помилок (неіснуючий користувач, порожній текст, невалідна розмова)
- Модульна структура (`models`, `services`, `storage`, `api`, `tests`)
- HTTP API + Postman collection
- Інтеграційний тест (xUnit)

## Відповіді на defense questions

1. **Повідомлення не губляться** — зберігаються в SQLite до доставки.
2. **Офлайн отримувач** — повідомлення в черзі; Delivery Service доставляє при наступній обробці (у прототипі — фоновий сервіс).
3. **Унікальність** — `Guid` для `messageId` та `userId`.
4. **Помилки** — 404 (користувач/розмова), 400 (порожній текст, невалідний перехід статусу).
5. **1M користувачів** — горизонтальне масштабування API, окремий Status/Delivery кластер, PostgreSQL, Redis/RabbitMQ замість in-memory черги.
