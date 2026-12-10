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
- [Предзащита (ЛР13)](docs/reports/lab-13.md)
- [Чеклист предзащиты](docs/predefense-check.md)
- [Пояснительная записка](docs/kursovaya-zapiska.md)

## Подготовка стенда

Понадобятся PostgreSQL 16 или 17, SDK .NET 8.0.400+ в ветке 8 и Node.js 22.18+ в ветке 22 либо 24.12+. Команды ниже для PowerShell. Каждый терминал начните из корня репозитория.

```powershell
git clone https://github.com/A9Line/lab-web-2026
cd lab-web-2026
```

## Сервер и PostgreSQL (ЛР10)

Запустите локальный PostgreSQL и создайте отдельную базу для API. Если PowerShell не видит `createdb` или `psql`, добавьте папку `bin` PostgreSQL в PATH.

```powershell
createdb -U postgres waste_removal
dotnet tool restore
cd backend
dotnet restore --locked-mode
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet user-secrets set 'ConnectionStrings:Default' 'Host=localhost;Port=5432;Database=waste_removal;Username=postgres;Password=ВАШ_ПАРОЛЬ'
dotnet ef database update
```

Подставьте свой пароль PostgreSQL и порт, если он отличается от 5432. Формат строки есть в `backend/appsettings.Development.json.example`. Вместо user-secrets можно передать строку через `ConnectionStrings__Default`. Миграции создают таблицы, справочники и четыре учебные учётки.

## Вход и права (ЛР11)

В том же терминале, внутри `backend`, задайте учебный пароль длиной от 12 символов и один раз запустите заполнение хэшей.

```powershell
dotnet user-secrets set 'DemoAuth:Password' '<ваш учебный пароль>'
dotnet run -- seed-demo-passwords
dotnet user-secrets remove 'DemoAuth:Password'
```

На экране входа понадобится этот учебный пароль и логин из матрицы. Заполненные хэши при повторном запуске сохраняются. [Учётки для проверки](docs/role-matrix.md#учётки-для-проверки)

## Запуск сервера

Из папки `backend` выполните `dotnet run`. Профиль `http` задаёт среду Development и адрес `http://localhost:5000`. Проверить запуск можно на `http://localhost:5000/health`, запросы вручную отправляются из `http://localhost:5000/swagger/index.html`.

## Запуск клиента

Во втором терминале откройте корень репозитория и выполните:

```powershell
cd frontend
npm ci
Copy-Item .env.example .env
npm run dev -- --port 5173 --strictPort
```

Откройте `http://localhost:5173`. В `.env.example` уже заданы `VITE_USE_MOCK=false` и `VITE_API_BASE_URL=http://localhost:5000`. API принимает запросы с cookie с адреса `http://localhost:5173`. После правки `.env` перезапустите Vite.

В Linux и macOS замените `Copy-Item` на `cp`, а среду задайте через `export ASPNETCORE_ENVIRONMENT=Development`.

## Проверка ЛР12

1. Войдите под заведующей. Для заявки о битых колбах подойдут лаборатория 3 и тип отхода 4.
2. Откройте карточку по номеру, назначьте инженера с ID 2. Заявка остаётся в `New`.
3. На `/login` выйдите и войдите под назначенным инженером. Откройте ту же карточку и нажмите «Взять в работу».
4. Сверьте ID и номер с ответом на POST в Network и строкой в `waste_requests`. Перезапустите API и откройте карточку ещё раз.

[Результаты ЛР12](docs/reports/lab-12.md) · [Маршруты и ответы API](docs/api-contract.md) · [Сценарий предзащиты](docs/predefense-check.md)

## База данных (ЛР9)

SQL-скрипты ЛР9 запускайте в отдельной базе. `db/schema.sql` пересоздаёт таблицы, поэтому для рабочей базы API используйте миграции EF.

```powershell
$env:PGCLIENTENCODING = 'UTF8'
createdb -U postgres waste_removal_sql
psql -U postgres -d waste_removal_sql -f db/schema.sql
psql -U postgres -d waste_removal_sql -f db/seed.sql
psql -U postgres -d waste_removal_sql -f db/queries.sql
```

Из `frontend` можно запустить `npm test` и `npm run build`. Для проверки API есть Swagger и [примеры HTTP](backend/backend.http). Коллекция Postman из ЛР8 относится к версии API до входа по cookie.
