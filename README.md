# FridgeChef — платформа підбору рецептів за наявними продуктами та планування раціону

Вебсистема для обліку домашніх запасів продуктів із контролем термінів придатності, інтелектуального ранжування рецептів, формування списку покупок та планування тижневого раціону.

**Технологічний стек:** C# / ASP.NET Core 8 Web API, .NET 8 Worker Service, PostgreSQL 16, React / TypeScript, Docker, Prometheus.

---

## Архітектура системи (Architecture as Code)

### 1. C4 Level 1 — System Context Diagram

```mermaid
C4Context
    title System Context Diagram — FridgeChef

    Person(user, "Користувач", "Веде облік продуктів, шукає рецепти, планує раціон та отримує сповіщення")
    Person(admin, "Адміністратор каталогу", "Додає та оновлює рецепти, інгредієнти й норми калорійності")

    System(fridgechef, "FridgeChef", "Вебплатформа підбору рецептів за наявними продуктами та планування раціону")

    System_Ext(notifications, "Сервіс сповіщень", "Зовнішній шлюз доставки нагадувань (Telegram Bot API / Email)")

    Rel(user, fridgechef, "Керує продуктами, шукає рецепти та планує меню", "HTTPS")
    Rel(admin, fridgechef, "Адмініструє базу рецептів та інгредієнтів", "HTTPS")
    Rel(fridgechef, notifications, "Надсилає нагадування про продукти, термін придатності яких спливає", "HTTPS")
```

### 2. C4 Level 2 — Container Diagram

```mermaid
C4Container
    title Container Diagram — FridgeChef

    Person(user, "Користувач / Адміністратор", "Взаємодіє із системою через браузер або мобільний пристрій")

    System_Boundary(fridgechef_boundary, "FridgeChef Platform") {
        Container(webapp, "Веб-застосунок (SPA)", "React / TypeScript", "Інтерфейс холодильника, пошуку рецептів, списку покупок і планувальника меню")
        Container(api, "Backend API", "C# / ASP.NET Core 8 Web API", "Бізнес-логіка: алгоритм підбору рецептів, облік продуктів, списання, авторизація")
        Container(worker, "Фоновий воркер", "C# / .NET 8 Worker Service", "Періодична перевірка термінів придатності продуктів та відправка сповіщень")
        ContainerDb(db, "База даних", "PostgreSQL 16", "Зберігання користувачів, продуктів у холодильнику, рецептів, списків покупок і планів меню")
    }

    System_Ext(notifications, "Сервіс сповіщень", "Telegram Bot API / Email")

    Rel(user, webapp, "Використовує", "HTTPS")
    Rel(webapp, api, "Надсилає запити", "JSON / HTTPS")
    Rel(api, db, "Читає та записує дані", "EF Core / SQL")
    Rel(worker, db, "Перевіряє терміни придатності та оновлює статус сповіщень", "EF Core / SQL")
    Rel(worker, notifications, "Надсилає нагадування про продукти", "HTTPS")
```

### 3. Модель 4+1 — Deployment View

```mermaid
flowchart TB
    Internet((Інтернет / Користувачі))

    subgraph VPC ["Віртуальна приватна мережа (VPC / Підмережа)"]
        FW["Файрвол (Security Group)\nВідкрито лише порти 22, 80 і 443"]

        subgraph VM ["Linux VM (Ubuntu, 2 vCPU, 4 ГБ RAM)"]
            subgraph Docker ["Docker Engine"]
                SPA["Container: Веб-застосунок\n(React / TypeScript)"]
                API["Container: Backend API\n(C# / ASP.NET Core 8)"]
                Worker["Container: Фоновий воркер\n(C# / .NET 8 Worker Service)"]
                DB[("Container: База даних\n(PostgreSQL 16)")]
                Vol[("Docker Volume\n(Постійне сховище БД)")]
                Prom["Container: Моніторинг\n(Prometheus)"]
            end
        end
    end

    Internet -->|HTTPS :443| FW
    FW --> SPA
    SPA -->|JSON / HTTPS| API
    API -->|EF Core / SQL| DB
    Worker -->|EF Core / SQL| DB
    DB --- Vol
    Prom -.->|Scrape metrics :15s| API
    Prom -.->|Scrape metrics :15s| Worker
```

---

## Документація та архітектурні рішення

* [Structurizr DSL модель (`docs/architecture/workspace.dsl`)](docs/architecture/workspace.dsl)
* [ADR-001: Модульний моноліт на C# (.NET 8) із окремим фоновим воркером замість мікросервісів](docs/adr/ADR-001-modular-monolith-and-worker.md)
* [ADR-002: PostgreSQL як основна база даних](docs/adr/ADR-002-postgresql-database.md)
