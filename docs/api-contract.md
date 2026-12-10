# Контракт API

Базовый адрес в разработке: `http://localhost:5000`

API использует JSON и определяет пользователя по cookie `waste_session`.

## Сессия

| Метод и путь | Успех |
|---|---|
| GET `/api/auth/csrf` | `200`, выдаёт `token` для запросов с изменениями |
| POST `/api/auth/login` | `200` и cookie, если верны `login` и `password` |
| GET `/api/auth/me` | `200`, ID, логин и роль пользователя |
| POST `/api/auth/logout` | `204`, завершает сессию в браузере |

Vue и Swagger сами получают токен для POST и PATCH. При ручном запросе передайте его в `X-CSRF-Token` вместе с cookie того же клиента. После входа или выхода нужен новый токен.

## Таблица методов

| Метод и путь | Тело запроса | Успех | Возможная ошибка |
|--------------|--------------|-------|------------------|
| GET `/api/waste-requests` | нет тела | 200, массив заявок или `[]` | 401 без входа |
| GET `/api/waste-requests/{id}` | нет тела | 200, объект заявки | 404, если такого ID нет |
| GET `/api/waste-requests/assignees` | нет тела | 200, список инженеров с `id` и `fullName` | 403, если роль не позволяет назначать |
| POST `/api/waste-requests` | `title`, `laboratoryId`, `wasteTypeId`, `description` | 201, объект с `id`, `number`, `status: "New"` | 400 при ошибке в полях |
| PATCH `/api/waste-requests/{id}/assignee` | `assigneeUserId` | 200, обновлённая заявка | 400 при ошибке в теле, 404 без заявки, 409, если заявка уже вышла из `New` |
| PATCH `/api/waste-requests/{id}/status` | `status` | 200, обновлённая заявка | 400 при неизвестном статусе, 404 без заявки, 409 при недопустимом переходе |

**Клиент не присылает** при создании: `id`, `number`, `status`, `createdByUserId`, `assigneeUserId`, `createdAt`, `updatedAt`. Всё это определяет сервер.

Все маршруты заявок требуют входа. Без сессии сервер отвечает `401`. Если роль не разрешает действие, сервер ответит `403`. При создании `createdByUserId` берётся из сессии. [Матрица ролей](role-matrix.md)

**Формат ошибок.** Валидация полей возвращает `400` со словарём `errors`. Для `404`, `409` и `500` используется `ProblemDetails`. Отказы `401` и `403` от cookie-схемы передаются без перенаправления на форму входа.

Несуществующая лаборатория, тип отхода или неверный ID инженера при назначении дают `400` с ошибкой по соответствующему полю.

Отмена выполняется через `PATCH …/status` со значением `Cancelled`.

## Пример: создание заявки

**Запрос:**
```http
POST /api/waste-requests
Content-Type: application/json
Cookie: waste_session=…; .AspNetCore.Antiforgery.…=…
X-CSRF-Token: …

{
  "title": "Вывоз отработанных кислот из лаборатории 214",
  "laboratoryId": 3,
  "wasteTypeId": 1,
  "description": "Накопилось 20 литров отработанной серной кислоты, требуется вывоз"
}
```

**Успех (201 Created):**
```json
{
  "id": 42,
  "number": "WR-2026-0042",
  "title": "Вывоз отработанных кислот из лаборатории 214",
  "description": "Накопилось 20 литров отработанной серной кислоты, требуется вывоз",
  "status": "New",
  "laboratoryId": 3,
  "wasteTypeId": 1,
  "createdByUserId": 1,
  "assigneeUserId": null,
  "createdAt": "2026-09-19T10:15:00Z",
  "updatedAt": "2026-09-19T10:15:00Z"
}
```

**Ошибка (400 Bad Request):**
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "title": ["Заголовок должен содержать от 5 до 80 символов"],
    "description": ["Описание должно содержать от 10 до 500 символов"]
  },
  "traceId": "00-…"
}
```

## Пример: список заявок

**Запрос:**
```http
GET /api/waste-requests
Cookie: waste_session=…
```

**Успех (200 OK):**
```json
[
  {
    "id": 42,
    "number": "WR-2026-0042",
    "title": "Вывоз отработанных кислот из лаборатории 214",
    "laboratoryId": 3,
    "wasteTypeId": 1,
    "assigneeUserId": null,
    "status": "New"
  },
  {
    "id": 41,
    "number": "WR-2026-0041",
    "title": "Вывоз люминесцентных ламп",
    "laboratoryId": 1,
    "wasteTypeId": 3,
    "assigneeUserId": 3,
    "status": "InProgress"
  }
]
```

Пустой список возвращается с кодом `200` и телом `[]`.

## Пример: назначение исполнителя

В обоих PATCH подставьте ID заявки из ответа на POST. Здесь для примера указан `42`.

**Запрос:**
```http
PATCH /api/waste-requests/42/assignee
Content-Type: application/json
Cookie: waste_session=…; .AspNetCore.Antiforgery.…=…
X-CSRF-Token: …

{
  "assigneeUserId": 2
}
```

**Успех (200 OK):**
```json
{
  "id": 42,
  "number": "WR-2026-0042",
  "status": "New",
  "assigneeUserId": 2,
  "updatedAt": "2026-09-19T11:00:00Z"
}
```

После назначения статус остаётся `New`.

## Пример: смена статуса

**Запрос (инженер берёт заявку в работу):**
```http
PATCH /api/waste-requests/42/status
Content-Type: application/json
Cookie: waste_session=…; .AspNetCore.Antiforgery.…=…
X-CSRF-Token: …

{
  "status": "InProgress"
}
```

**Успех (200 OK):**
```json
{
  "id": 42,
  "number": "WR-2026-0042",
  "status": "InProgress",
  "assigneeUserId": 2,
  "updatedAt": "2026-09-19T11:30:00Z"
}
```

При попытке перейти из `New` в `Closed` назначенный инженер получит `409`. На чужой заявке сервер ответит `403`.
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Действие противоречит состоянию заявки",
  "status": 409,
  "detail": "Недопустимый переход статуса: New → Closed",
  "traceId": "00-…"
}
```

## Допустимые значения статуса

В API и в базе данных используются только четыре английских кода:

- `New` («Новая»)
- `InProgress` («В работе»)
- `Closed` («Выполнена»)
- `Cancelled` («Отменена»)
