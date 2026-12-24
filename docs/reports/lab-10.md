# Лабораторная работа 10. EF Core: сервер пишет в базу

Студент: Салават Исмагилов · Группа: ТРИС-2-23

Тема: Вывоз отходов лаборатории.

## Что сделано

Сервис заявок больше не хранит список в памяти, а работает с PostgreSQL через EF Core. Адреса, JSON и коды ответов остались как в ЛР8.

```text
backend/
├── Data/AppDbContext.cs
├── Migrations/
│   ├── 20261123165212_InitialCreate.cs
│   ├── 20261123165212_InitialCreate.Designer.cs
│   ├── 20261210031109_AlignWasteRequestSchema.cs
│   ├── 20261210031109_AlignWasteRequestSchema.Designer.cs
│   ├── 20261224104720_AddRoleAndStatusLookups.cs
│   ├── 20261224104720_AddRoleAndStatusLookups.Designer.cs
│   └── AppDbContextModelSnapshot.cs
├── Models/
│   ├── WasteRequest.cs
│   ├── Laboratory.cs
│   ├── WasteType.cs
│   ├── Role.cs
│   ├── RequestStatus.cs
│   └── User.cs
└── Services/WasteRequestService.cs
```

Пакеты: `Npgsql.EntityFrameworkCore.PostgreSQL` 8.0.11 и `Microsoft.EntityFrameworkCore.Design` 8.0.34 (ветка 8, как у проекта). Инструмент `dotnet-ef` 8.0.34 поставлен локально через `dotnet-tools.json`, чтобы у всех была одна версия: `dotnet tool restore`.

Сервис зарегистрирован как `Scoped`, потому что `AppDbContext` создаётся на каждый запрос. Контроллер почти не менялся: методы стали `async`.

## Строка подключения

Пароля в репозитории нет. Строка подключения лежит в user-secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=waste_removal;Username=postgres;Password=..."
```

Файл `secrets.json` хранится в профиле Windows (`%APPDATA%\Microsoft\UserSecrets\...`), а не в папке проекта. В `appsettings.json` ключ `ConnectionStrings:Default` пустой. Если строку не задать, сервер сразу пишет, где её задать, и не запускается.

По замечанию преподавателя добавлен файл `appsettings.Development.json.example` с плейсхолдером вместо рабочего пароля. [Файл примера](../../backend/appsettings.Development.json.example) · [Замечание](https://github.com/A9Line/lab-web-2026/issues/2)

## Модель и таблицы

Имена в C# остались в PascalCase, а в базе такие же, как в `db/schema.sql` ЛР9. Всё настроено явно в `OnModelCreating`:

| C# | PostgreSQL |
|----|------------|
| `WasteRequest` | `waste_requests` |
| `Id` | `id` |
| `Number` | `number varchar(32)` |
| `Title` | `title varchar(80)` |
| `Description` | `description varchar(500)` |
| `LaboratoryId` | `laboratory_id` |
| `WasteTypeId` | `waste_type_id` |
| `CreatedByUserId` | `created_by_user_id` |
| `AssigneeUserId` | `assignee_user_id` (NULL) |
| `CreatedAt` / `UpdatedAt` | `created_at` / `updated_at` |
| `WasteRequest.Status` (enum) | `status varchar(16)`, внешний ключ на `statuses.code` |
| `User.Role` | `role varchar(32)`, внешний ключ на `roles.code` |

Для названий лабораторий и типов отходов, ФИО, логина и хэша пароля в `AppDbContext` указаны ограничения длины. В PostgreSQL им соответствует `varchar(n)`. База проверяет длину темы и описания через CHECK, а коды ролей и статусов через внешние ключи. [Типы полей](https://github.com/A9Line/lab-web-2026/issues/9) и [справочники](https://github.com/A9Line/lab-web-2026/issues/10)

После доработки типы, ограничения и индексы совпадают с `db/schema.sql`. У статуса есть `DEFAULT 'New'`. Запросы с фильтром по статусу и сортировкой по дате поддерживает индекс `waste_requests_status_created_at_idx` на `(status, created_at DESC)`. [Замечание о типах](https://github.com/A9Line/lab-web-2026/issues/1) · [Замечание об индексах](https://github.com/A9Line/lab-web-2026/issues/4)

Через `HasData` загружаются 3 лаборатории, 4 типа отходов, 3 роли, 4 статуса и 4 пользователя. Восемь заявок из `seed.sql` относятся только к отдельной базе ЛР9.

## Миграция

В базе API миграции применяются командой `dotnet ef database update` из папки `backend`. `InitialCreate` создаёт исходные таблицы, `AlignWasteRequestSchema` меняет типы и индексы заявок. Третья миграция `AddRoleAndStatusLookups` проверяет длину старых значений, меняет типы полей и заполняет справочники до добавления внешних ключей. Существующие коды ролей и статусов подходят для связи напрямую.

На PostgreSQL 17 проверил новую базу и обновление с предыдущей миграции. Сравнил четыре заявки в разных статусах и четыре учётные записи вместе с хэшами паролей до обновления, после него, после отката и повторного применения. Все значения совпали. Отдельно проверил логин из 100 букв и пробела в конце. Миграция остановилась, все 101 символ сохранились.

### Первая сдача

```powershell
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Перед `database update` в учебной базе `waste_removal` удалил таблицы ЛР9, созданные `schema.sql`, чтобы схема была создана миграцией. Результат `\d waste_requests`:

```text
Индексы:
    "waste_requests_pkey" PRIMARY KEY, btree (id)
    "IX_waste_requests_created_by_user_id" btree (created_by_user_id)
    "IX_waste_requests_waste_type_id" btree (waste_type_id)
    "waste_requests_assignee_user_id_idx" btree (assignee_user_id)
    "waste_requests_laboratory_id_idx" btree (laboratory_id)
    "waste_requests_number_key" UNIQUE, btree (number)
    "waste_requests_status_idx" btree (status)
Ограничения-проверки:
    "waste_requests_description_check" CHECK (char_length(description) >= 10 AND char_length(description) <= 500)
    "waste_requests_status_check" CHECK (status = ANY (ARRAY['New'::text, 'InProgress'::text, 'Closed'::text, 'Cancelled'::text]))
    "waste_requests_title_check" CHECK (char_length(title) >= 5 AND char_length(title) <= 80)
Ограничения внешнего ключа:
    "waste_requests_assignee_user_id_fkey" FOREIGN KEY (assignee_user_id) REFERENCES users(id)
    "waste_requests_created_by_user_id_fkey" FOREIGN KEY (created_by_user_id) REFERENCES users(id)
    "waste_requests_laboratory_id_fkey" FOREIGN KEY (laboratory_id) REFERENCES laboratories(id)
    "waste_requests_waste_type_id_fkey" FOREIGN KEY (waste_type_id) REFERENCES waste_types(id)
```

В `__EFMigrationsHistory` появилась строка `20261123165212_InitialCreate`.

## Что изменилось в API

- PostgreSQL вычисляет следующий номер за год и создаёт заявку одной командой `INSERT … RETURNING`. При совпадении номера с параллельным запросом срабатывает UNIQUE, API возвращает `409`.
- Неверные `laboratoryId`, `wasteTypeId` и `X-User-Id` дают `400` по конкретному полю. Сервис определяет поле по имени нарушенного внешнего ключа. Для `assigneeUserId` действует прежняя проверка при назначении.
- Запросы списка и карточки выбирают поля для `WasteRequestResponse` через LINQ. Список сортируется по дате создания и затем по ID. [Замечание о запросах](https://github.com/A9Line/lab-web-2026/issues/3)
- В коллекции Postman и `backend.http` пользователи заменены на существующих: 1 — заведующий, 2 и 3 — инженеры, тип отхода 1.

## Рестарт-тест при первой сдаче

1. PostgreSQL запущен, API запущен на `http://localhost:5000`.
2. POST создал заявку:

```json
{"id":4,"number":"WR-2026-0004","title":"Вывоз ртутных ламп из 214","status":"New","laboratoryId":3,"wasteTypeId":3,"createdByUserId":1,"assigneeUserId":null, ...}
```

3. API остановлен и запущен снова.
4. `GET /api/waste-requests/4` → 200, те же поля:

```json
{"id":4,"number":"WR-2026-0004","title":"Вывоз ртутных ламп из 214","status":"New","laboratoryId":3,"wasteTypeId":3,"createdByUserId":1,"assigneeUserId":null, ...}
```

5. Та же строка в базе:

```text
 id |    number    |           title           | status
----+--------------+---------------------------+--------
  4 | WR-2026-0004 | Вывоз ртутных ламп из 214 | New
(1 строка)
```

## LINQ и SQL

В Development EF пишет в консоль выполненный SQL. Поиск заявки по id в сервисе:

```csharp
var requests = _db.WasteRequests.AsNoTracking().Where(r => r.Id == id);
return ProjectResponses(requests).FirstOrDefaultAsync();
```

EF выполнил:

```sql
SELECT w.id, w.number, w.title, w.description, w.status, w.laboratory_id, w.waste_type_id,
       w.created_by_user_id, w.assignee_user_id, w.created_at, w.updated_at
FROM waste_requests AS w
WHERE w.id = @__id_0
LIMIT 1
```

То есть `.Where`/`FirstOrDefault` с условием превращается в `WHERE`, а «первая или null» — в `LIMIT 1`. Если не найдено, сервис возвращает `null`, контроллер отвечает 404.

## Проверка

После доработки снова прошли сборку и проверили API на временной базе PostgreSQL 17. В журнале EF на успешный POST зафиксирована одна команда `INSERT`. Три проверки внешних ключей вернули `400`, назначение и смена статуса прошли, а заявка `WR-2026-0001` осталась доступна после перезапуска API.

При первой сдаче:

- [x] `dotnet build`: 0 ошибок, 0 предупреждений.
- [x] Миграция создана и применена, таблицы видны в `psql`.
- [x] Коллекция Postman прошла целиком (201, 400, 404, 409, оба PATCH).
- [x] Дополнительно 25 запросов: все коды как в ЛР8, плюс 400 на несуществующую лабораторию и пользователя.
- [x] Рестарт-тест: заявка id=4 на месте после перезапуска API.
- [x] Пароль и строка подключения не в Git, миграции в Git.

## Ответы на вопросы

Миграция отличается от `schema.sql` тем, что её создаёт EF по классам C#, и база помнит, какие миграции уже применены (`__EFMigrationsHistory`). Поменял модель — добавил новую миграцию, и `database update` применит только её. `schema.sql` просто пересоздаёт всё с нуля и про версии ничего не знает.

Пароль лежит в user-secrets в профиле Windows, вне репозитория. На другой машине его задают своей командой `dotnet user-secrets set` или переменной окружения `ConnectionStrings__Default`.

`FirstOrDefaultAsync(r => r.Id == id)` соответствует `SELECT ... FROM waste_requests WHERE id = ... LIMIT 1`.
