# Информационная система управления вывозом лабораторных отходов

## Лабораторная работа

Лабораторные работы по дисциплине «РИС и Web».

## Тема проекта

Вывоз отходов лаборатории.

## Студент

ФИО: Салават Исмагилов

Группа: ТРИС-2-23

## Технологический стек

- Vue 3
- ASP.NET Core
- PostgreSQL

## Статус темы

На проверке

## Документация

- [Заявка на тему](docs/project-proposal.md)
- [Требования (ЛР1)](docs/lab-01-requirements.md)
- [Архитектура (ЛР2)](docs/architecture.md)
- [Модель данных (ЛР2)](docs/data-model.md)
- [Контракт API (ЛР2)](docs/api-contract.md)
- [Матрица требований (ЛР2)](docs/requirements-matrix.md)
- [Компоненты и маршруты (ЛР4)](docs/reports/lab-04.md)
- [Форма и список в памяти (ЛР5)](docs/reports/lab-05.md)
- [Клиент API и mock (ЛР6)](docs/reports/lab-06.md)
- [Каркас Web API (ЛР7)](docs/reports/lab-07.md)
- [REST: заявки и проверка полей (ЛР8)](docs/reports/lab-08.md)
- [Коллекция запросов Postman (ЛР8)](docs/api-collection/waste-requests.postman_collection.json)
- [PostgreSQL и SQL (ЛР9)](docs/reports/lab-09.md)
- [EF Core: сервер пишет в базу (ЛР10)](docs/reports/lab-10.md)
- [Матрица ролей к ЛР11](docs/role-matrix.md)
- [Вход и доступ (ЛР11)](docs/reports/lab-11.md)
- [Сквозная сборка (ЛР12)](docs/reports/lab-12.md)
- [Проверка критериев из ТЗ](docs/acceptance-check.md)
- [Известные ограничения](docs/known-defects.md)

## Запуск клиента

Нужен Node.js 22.18+ в ветке 22 или 24.12+.

    cd frontend
    npm ci
    Copy-Item .env.example .env
    npm run dev -- --port 5173 --strictPort

Откройте `http://localhost:5173`.

Список заявок открыт на `/`, форма создания находится на `/new`. Войти и выйти можно на `/login`. Номер заявки в списке открывает карточку.

Для ЛР12 в `.env` нужны `VITE_USE_MOCK=false` и `VITE_API_BASE_URL=http://localhost:5000`. API принимает запросы с cookie с адреса `http://localhost:5173`. Используйте `localhost` в обоих адресах. После правки `.env` перезапустите Vite.

Проверки клиента: `npm test` и `npm run build` из `frontend`.

## Запуск сервера

Нужен SDK .NET 8.0.400 или новее в ветке 8.0. В облачной среде установлен SDK 8.0.426 в `/workspace/.dotnet`.

```bash
cd backend
dotnet restore --locked-mode
dotnet run
```

Перед первым запуском создайте базу PostgreSQL и задайте строку подключения по инструкции ниже. [Сервер и PostgreSQL](#сервер-и-postgresql-лр10)

API: `http://localhost:5000`.
Swagger в Development: `http://localhost:5000/swagger/index.html`.
Профиль `http` в `Properties/launchSettings.json` задаёт порт 5000 и среду Development.

```bash
curl http://localhost:5000/health
curl http://localhost:5000/info
```

`/health` возвращает `ok` и проверяет живость процесса. `/info` возвращает название системы, среду и пометку ЛР12.
Создание заявки проверяется через POST из таблицы ниже.

### Заявки

| Метод и путь | Успех | Отказы |
|---|---:|---|
| `GET /api/waste-requests` | 200, массив или `[]` | 401 |
| `GET /api/waste-requests/{id}` | 200 | 404 |
| `GET /api/waste-requests/assignees` | 200, список инженеров | 401, 403 |
| `POST /api/waste-requests` | 201, `status: "New"` | 400 |
| `PATCH /api/waste-requests/{id}/assignee` | 200 | 400, 404, 409 |
| `PATCH /api/waste-requests/{id}/status` | 200 | 400, 404, 409 |

Для запросов к заявкам сначала войдите. Без входа API вернёт `401`. Если роль не даёт нужного права, API вернёт `403`. [Матрица ролей](docs/role-matrix.md)

Запросы для ЛР11 есть в Swagger и `backend/backend.http`. Коллекция Postman относится к версии ЛР8.

Чтобы проверить журнал в Development, запустите `FailureSimulation__CreateWasteRequest=true dotnet run`. Тогда валидный POST вернёт 500, а в консоли появится строка `CreateWasteRequest failed; …`. По умолчанию флаг выключен.

Заявки сохраняются в PostgreSQL. Если указать несуществующую лабораторию, тип отходов или неверный ID инженера, API вернёт `400` с указанием поля.

Если в облачной среде команда `dotnet` не найдена, перед запуском выполните:

```bash
export DOTNET_ROOT=/workspace/.dotnet
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_HOME=/workspace/.dotnet-home
export NUGET_PACKAGES=/workspace/.nuget/packages
```

Сервер собирается командой `dotnet build --no-restore` из `backend`. Примеры проверки прав через Swagger есть в отчёте ЛР11.

## База данных (ЛР9)

Нужен PostgreSQL 17 (подойдёт и 16). Скрипты лежат в `db`, запускать из корня репозитория по порядку:

```powershell
createdb -U postgres waste_removal_sql
psql -U postgres -d waste_removal_sql -f db/schema.sql
psql -U postgres -d waste_removal_sql -f db/seed.sql
psql -U postgres -d waste_removal_sql -f db/queries.sql
```

В Windows сначала выполнить `$env:PGCLIENTENCODING="UTF8"`, иначе русские строки из файлов прочитаются в кодировке консоли.

`schema.sql` можно запускать повторно: он удаляет и создаёт заново только таблицы проекта. После него снова запустить `seed.sql`.

При подключении используйте пароль, заданный при установке PostgreSQL.

## Сервер и PostgreSQL (ЛР10)

Сервер работает с базой через EF Core (Npgsql). Миграция из `backend/Migrations` создаёт схему, добавляет справочники и четырёх учебных пользователей. Имена таблиц и столбцов те же, что в `db/schema.sql`.

`db/schema.sql` удаляет таблицы проекта, поэтому в базе API его не запускать. Для SQL-скриптов ЛР9 лучше создать отдельную базу, например `waste_removal_sql`.

1. Создать базу (один раз): `createdb -U postgres waste_removal`.
2. Задать строку подключения в user-secrets (хранится вне репозитория):

```powershell
cd backend
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=waste_removal;Username=postgres;Password=ВАШ_ПАРОЛЬ"
```

Формат строки подключения показан в `backend/appsettings.Development.json.example`. Рабочий пароль хранится в user-secrets. Вместо user-secrets можно задать переменную окружения `ConnectionStrings__Default`. В `appsettings.json` ключ оставлен пустым. Без строки подключения сервер напишет, где её задать.

3. Применить миграции. Инструмент `dotnet-ef` 8.0.34 закреплён в `dotnet-tools.json` в корне репозитория:

```powershell
dotnet tool restore
cd backend
$env:ASPNETCORE_ENVIRONMENT="Development"   # чтобы dotnet ef прочитал user-secrets
dotnet ef database update
```

4. Запустить `dotnet run`. API будет доступен на `http://localhost:5000`.

После изменения модели создайте миграцию через `dotnet ef migrations add ИмяИзменения`, затем выполните `dotnet ef database update`.

## Вход и права (ЛР11)

Вход работает по cookie. Хэши паролей делает `PasswordHasher<User>` из ASP.NET Core Identity. После миграций задайте учебный пароль длиной от 12 символов и один раз запустите заполнение хэшей в Development.

```powershell
cd backend
dotnet user-secrets set "DemoAuth:Password" "<ваш учебный пароль>"
dotnet run -- seed-demo-passwords
dotnet user-secrets remove "DemoAuth:Password"
dotnet run
```

Для входа используйте свой учебный пароль и логин из матрицы. При повторном запуске заполненные хэши сохранятся. [Учётки для проверки](docs/role-matrix.md#учётки-для-проверки)

## Проверка ЛР12

1. Запустите PostgreSQL, API и Vite. Войдите под заведующей и создайте заявку через форму. Для примера с битой посудой подойдут лаборатория 3 и тип отхода 4.
2. Откройте карточку по номеру заявки, выберите инженера с ID 2 и нажмите «Назначить». Статус останется `New`.
3. На `/login` выйдите и войдите под назначенным инженером. Откройте ту же карточку и нажмите «Взять в работу».
4. Сверьте ID и номер карточки с ответом на POST в Network и строкой в `waste_requests`. Перезапустите API и откройте карточку снова. Если сессия завершилась, войдите ещё раз. [Результаты проверки](docs/reports/lab-12.md)
