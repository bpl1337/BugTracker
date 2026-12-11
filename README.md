<div align="center">

# 🐞 БагТрек

**Система учёта ошибок для небольших команд разработки**

Тестировщик находит баг --> тимлид планирует --> разработчик исправляет --> тестировщик проверяет.
Всё по ролям, с историей, вложениями и уведомлениями.

[![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-Web_API-5C2D91?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core)
[![EF Core](https://img.shields.io/badge/EF_Core-10-68217A?style=for-the-badge)](https://learn.microsoft.com/ef/core)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1?style=for-the-badge&logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?style=for-the-badge&logo=docker&logoColor=white)](https://docs.docker.com/compose/)
[![Caddy](https://img.shields.io/badge/Caddy-HTTPS-1F88C0?style=for-the-badge&logo=caddy&logoColor=white)](https://caddyserver.com/)

### 🌐 [bug-tracker.duckdns.org](https://bug-tracker.duckdns.org) · 📘 [Swagger](https://bug-tracker.duckdns.org/swagger)

</div>

---

## 📑 Содержание

- [О проекте](#-о-проекте)
- [Возможности](#-возможности)
- [Жизненный цикл бага](#-жизненный-цикл-бага)
- [Роли](#-роли)
- [Архитектура](#-архитектура)
- [Стек](#-стек)
- [Структура репозитория](#-структура-репозитория)
- [Запуск локально](#-запуск-локально)
- [Деплой на сервер](#-деплой-на-сервер)
- [API](#-api)
- [Команда](#-команда)

---

## 💡 О проекте

БагТрек сделан в рамках дисциплины **«Основы прямого проектирования»**.
Код строился максимально близко к диаграммам: МПП,
диаграммам последовательностей **SD‑01…SD‑06** и сценариям **C1–C9**.
Там, где реализация отошла от диаграмм, подготовлены пары «до — после».

Бизнес-правила живут в доменных сущностях: статус бага нельзя
поменять «в обход», только через методы `Plan`, `Reject`, `TakeInWork`,
`SubmitForReview`, `Verify`, которые сами проверяют роль, статус и данные.

---

## ✨ Возможности

| | Функция | Что умеет |
|---|---|---|
| 👤 | **Аккаунты** | Регистрация, вход по cookie, выход, «кто я» |
| 📁 | **Проекты** | Несколько проектов у пользователя, ключ проекта (`B`, `ADM`…), переключение |
| 👥 | **Участники** | Добавить по почте, сменить роль, убрать из проекта |
| 🏷️ | **Релизы** | Версия и плановая дата, выпуск релиза |
| 🐞 | **Баги** | Шаги воспроизведения, ожидаемый и фактический результат, серьёзность, приоритет |
| 🔍 | **Похожие баги** | Подсказка дубликатов по заголовку ещё до создания |
| 🧠 | **Подсказки** | Приоритет по серьёзности, дедлайн по приоритету (P1 +2 дня, P2 +7, P3 +14) |
| 📎 | **Вложения** | Скриншоты `png/jpg/jpeg` и логи `log/txt`, до 10 МБ |
| 💬 | **Комментарии и история** | Каждое изменение поля записывается в историю бага |
| 🔗 | **Ссылки на исправление** | `!67` превращается в ссылку на PR/MR из адреса репозитория проекта |
| 🔔 | **Уведомления** | О назначении, возврате на доработку, закрытии; счётчик непрочитанных |

---

## 🔄 Жизненный цикл бага

```mermaid
stateDiagram-v2
    direction LR
    [*] --> New: Тестировщик создаёт
    New --> Planned: Тимлид планирует
    New --> Rejected: Тимлид отклоняет
    Planned --> InProgress: Разработчик берёт в работу
    InProgress --> InReview: Передать на проверку
    InReview --> Closed: Исправлено ✅
    InReview --> NeedsRework: Не исправлено ❌
    NeedsRework --> InReview: Передать повторно
    Closed --> [*]
    Rejected --> [*]
```

| Статус | Значение |
|---|---|
| `New` | Новый, ждёт решения тимлида |
| `Planned` | Запланирован: приоритет, релиз, дедлайн, ответственный |
| `InProgress` | Разработчик исправляет |
| `InReview` | Исправление ждёт проверки тестировщиком |
| `NeedsRework` | Проверка не прошла, вернулся разработчику |
| `Closed` | Исправлен и проверен |
| `Rejected` | Отклонён (дубликат, не воспроизводится, не баг…) |

---

## 🎭 Роли

Роль — это тип участия в проекте (наследование `ProjectMembership` → `Teamlead` / `Developer` / `Tester`).
Один человек в разных проектах может иметь разные роли.

| Действие | 👑 Тимлид | 🛠️ Разработчик | 🧪 Тестировщик |
|---|:---:|:---:|:---:|
| Создать баг, приложить файлы | | | ✅ |
| Запланировать / отклонить | ✅ | | |
| Назначить ответственного | ✅ | | |
| Взять в работу | | ✅ | |
| Передать на проверку | | ✅ | |
| Проверить исправление | | | ✅ |
| Управлять участниками и релизами | ✅ | | |
| Комментировать | ✅ | ✅ | ✅ |

---

## 🏗️ Архитектура

```mermaid
flowchart LR
    U([🧑‍💻 Браузер]) -->|HTTPS| C[Caddy<br/>TLS]
    C --> A

    subgraph A [ASP.NET Core · контейнер app]
        direction TB
        F[frontend/<br/>статические HTML/CSS/JS] 
        CT[Controllers<br/>+ DTO] --> S[BugTrackerService]
        S --> D[Domain<br/>сущности и правила]
        S --> DB[(AppDbContext<br/>EF Core)]
        S --> FS[AttachmentStorage]
        EH[DomainExceptionHandler<br/>→ ProblemDetails]
    end

    DB --> P[(PostgreSQL 17)]
    FS --> V[[том files]]
```

**Слои:**

- **Controllers** — принимают HTTP-запрос, достают пользователя из cookie, переводят DTO ↔ домен.
- **Services** — загружают сущности одним запросом, вызывают метод сущности, сохраняют.
- **Domain** — сущности, перечисления и правила. Ошибки — свои исключения:

| Исключение | HTTP |
|---|---|
| `DomainException` | `400 Bad Request` |
| `ForbiddenException` | `403 Forbidden` |
| `NotFoundException` | `404 Not Found` |
| без cookie | `401 Unauthorized` |

Все ошибки приходят в формате **ProblemDetails**, текст для пользователя — в поле `detail`.

---

## 🧰 Стек

**Бэкенд:** ASP.NET Core Web API · .NET 10 · EF Core 10 (Code First) · Npgsql · Swashbuckle
**База:** PostgreSQL 17
**Фронтенд:** чистые HTML + CSS + JavaScript (`fetch`), без фреймворков
**Инфраструктура:** Docker, Docker Compose, Caddy (автоматический HTTPS), VPS на Ubuntu 24.04
**Безопасность:** cookie `HttpOnly` + `SameSite=Lax`, хеш паролей `PasswordHasher`, ключи Data Protection в томе, параметризованные запросы EF Core, ufw + fail2ban на сервере

---

## 📂 Структура репозитория

```text
BugTracker/
├── Auth/                 claims пользователя (ToPrincipal, GetUserId)
├── Controllers/          Account, Projects, Members, Releases, Bugs, Notifications, Reference
├── Dtos/                 запросы и ответы API
├── Domain/
│   ├── Entities/         User, Project, Bug, Release, Comment, Attachment, CodeChange…
│   ├── Enums/            BugStatus, Severity, BugPriority, RejectionReason…
│   ├── Exceptions/       DomainException, ForbiddenException, NotFoundException
│   └── Validation/       правила ввода текста
├── ErrorHandling/        DomainExceptionHandler → ProblemDetails
├── Services/             BugTrackerService, AttachmentStorage
├── Data/                 AppDbContext, конфигурации, миграции
├── frontend/             страницы сайта (pages/, js/, css/)
├── deploy/               deploy.sh, backup.sh, seed-demo.sql
├── Dockerfile
├── docker-compose.yml    postgres + app + caddy
└── Caddyfile
```

---

## 🚀 Запуск локально

**Нужно:** .NET 10 SDK и PostgreSQL (или Docker).

```bash
git clone https://github.com/bpl1337/BugTracker.git
cd BugTracker

dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Host=localhost;Port=5432;Database=bugtracker;Username=bugtracker;Password=<пароль>"

dotnet run
```

Миграции применяются сами при старте приложения.

- Сайт: <http://localhost:5290>
- Swagger: <http://localhost:5290/swagger>

<details>
<summary>🐳 Всё в Docker одной командой</summary>

```bash
echo "POSTGRES_PASSWORD=<пароль>" > .env
docker compose up -d --build
```

Сайт откроется на <http://localhost>.

</details>

---

## ☁️ Деплой на сервер

```bash
ssh root@<сервер>
cd /opt/bugtracker-app
bash deploy/deploy.sh
```

`deploy.sh` подтягивает код (`git pull --ff-only`) и пересобирает контейнеры.

Для HTTPS в `.env` на сервере указывается домен — Caddy сам получит сертификат:

```env
POSTGRES_PASSWORD=<пароль>
SITE_ADDRESS=bug-tracker.duckdns.org
```

**Бэкап** базы и вложений в `/opt/backups`:

```bash
bash deploy/backup.sh
```

**Демо-данные** (проекты Shop и Админка, участники, релизы, баги в разных статусах):

```bash
docker compose exec -T postgres psql -U bugtracker -d bugtracker < deploy/seed-demo.sql
```

| Том | Что хранит |
|---|---|
| `pgdata` | база PostgreSQL |
| `files` | вложения к багам |
| `keys` | ключи Data Protection (чтобы cookie не слетали после перезапуска) |
| `caddy_data` | TLS-сертификаты |

---

## 📡 API

Все маршруты, кроме регистрации и входа, требуют cookie `bugtracker.auth`.
Перечисления в JSON передаются строками, даты — в формате `yyyy-MM-dd`.

<details>
<summary><b>👤 Аккаунт</b> — <code>/api/account</code></summary>

| Метод | Путь | Описание |
|---|---|---|
| `POST` | `/register` | Регистрация |
| `POST` | `/login` | Вход |
| `POST` | `/logout` | Выход |
| `GET` | `/me` | Текущий пользователь |

</details>

<details>
<summary><b>📁 Проекты, участники, релизы</b> — <code>/api/projects</code></summary>

| Метод | Путь | Описание |
|---|---|---|
| `GET` | `/` | Мои проекты |
| `POST` | `/` | Создать проект |
| `GET` | `/{key}` | Проект по ключу |
| `GET` | `/{key}/members` | Участники |
| `POST` | `/{key}/members` | Добавить участника |
| `PUT` | `/{key}/members/{userId}/role` | Сменить роль |
| `DELETE` | `/{key}/members/{userId}` | Убрать участника |
| `GET` | `/{key}/releases` | Релизы |
| `POST` | `/{key}/releases` | Добавить релиз |
| `POST` | `/{key}/releases/{version}/release` | Выпустить релиз |

</details>

<details>
<summary><b>🐞 Баги</b> — <code>/api/projects/{key}/bugs</code></summary>

| Метод | Путь | Описание |
|---|---|---|
| `GET` | `/` | Список с фильтрами и поиском |
| `GET` | `/similar?title=` | Похожие баги |
| `GET` | `/{code}` | Карточка бага |
| `POST` | `/` | Создать баг |
| `POST` | `/{code}/comments` | Комментарий |
| `POST` | `/{code}/attachments` | Загрузить файл (multipart) |
| `GET` | `/{code}/attachments/{id}` | Скачать файл |
| `POST` | `/{code}/plan` | Запланировать |
| `POST` | `/{code}/reject` | Отклонить |
| `POST` | `/{code}/assign` | Назначить ответственного |
| `POST` | `/{code}/take` | Взять в работу |
| `POST` | `/{code}/submit` | Передать на проверку |
| `POST` | `/{code}/verify` | Проверить исправление |

</details>

<details>
<summary><b>🔔 Уведомления и справочники</b></summary>

| Метод | Путь | Описание |
|---|---|---|
| `GET` | `/api/notifications?unreadOnly=` | Уведомления (новые сверху) |
| `GET` | `/api/notifications/unread-count` | Счётчик непрочитанных |
| `POST` | `/api/notifications/{id}/read` | Отметить прочитанным |
| `POST` | `/api/notifications/read-all` | Прочитать все |
| `GET` | `/api/today` | Сегодняшняя дата сервера |
| `GET` | `/api/suggestions/priority` | Приоритет по серьёзности |
| `GET` | `/api/suggestions/deadline` | Дедлайн по приоритету |

</details>

Полное описание запросов и ответов — в **[Swagger](https://bug-tracker.duckdns.org/swagger)**.

---

## 👥 Команда

| | Кто | Что делал |
|---|---|---|
| ⚙️ | **Имя Фамилия** | Бэкенд, база данных, Docker, деплой и сервер, диаграммы |
| 🎨 | **[bpl1337](https://github.com/bpl1337)** | Фронтенд |

<div align="center">

---

Сделано с ☕ и 🐞 в 2026 году · «Основы прямого проектирования»

</div>
