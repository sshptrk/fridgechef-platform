# FridgeChef — платформа підбору рецептів за наявними продуктами та планування раціону

Вебсистема для обліку домашніх запасів продуктів із контролем термінів придатності, інтелектуального ранжування рецептів, формування списку покупок та планування тижневого раціону.

**Технологічний стек:** C# / ASP.NET Core 8 Web API, .NET 8 Worker Service, PostgreSQL 16, React / TypeScript, Docker, Prometheus.

---

## Архітектура системи (Architecture as Code)

Архітектуру спроєктовано за моделлю C4 та представленням розгортання (Deployment View) із моделі 4+1. Вихідний код моделі зберігається у файлі [`docs/architecture/workspace.dsl`](docs/architecture/workspace.dsl).

### 1. C4 Level 1 — System Context Diagram
![System Context Diagram](docs/architecture/system-context.png)

### 2. C4 Level 2 — Container Diagram
![Container Diagram](docs/architecture/containers.png)

### 3. Модель 4+1 — Deployment View
![Deployment View](docs/architecture/deployment.png)

---

## Документація та архітектурні рішення

* [Structurizr DSL модель (`docs/architecture/workspace.dsl`)](docs/architecture/workspace.dsl)
* [ADR-001: Модульний моноліт на C# (.NET 8) із окремим фоновим воркером замість мікросервісів](docs/adr/ADR-001-modular-monolith-and-worker.md)
* [ADR-002: PostgreSQL як основна база даних](docs/adr/ADR-002-postgresql-database.md)
