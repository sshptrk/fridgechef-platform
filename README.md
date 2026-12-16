# FridgeChef — розподілена веб-платформа персоналізованого підбору рецептів

Веб-платформа для обліку домашніх запасів продуктів із контролем термінів придатності, персоналізованого ранжування рецептів за коефіцієнтом покриття інгредієнтів ($K_{cov}$), конвеєром безперервної інтеграції (CI/CD) та системою спостережуваності у реальному часі.

**Технологічний стек:** C# / ASP.NET Core 10 Web API, .NET 10 Worker Service, PostgreSQL 16, Nginx + HTML5/JS, Docker Compose, GitHub Actions + Trivy, Prometheus, Grafana, Terraform, Ansible.

---

## Швидкий старт (локальне розгортання 8 сервісів)

1. Скопіюйте шаблон змінних середовища та за потреби вкажіть параметри Telegram-бота:
   ```bash
   cp .env.example .env
   ```
2. Запустіть основний застосунок разом зі стеком моніторингу однією командою:
   ```bash
   docker compose -f docker-compose.yml -f docker-compose.monitoring.yml up -d --build
   ```
3. Перевірте статус контейнерів та відкрийте сервіси:
   * **Веб-інтерфейс FridgeChef:** http://localhost:8080
   * **Метрики API (Prometheus format):** http://localhost:8080/api/fridge (проксі) або всередині мережі `:8080/metrics`
   * **Prometheus TSDB:** http://localhost:9090
   * **Grafana (дашборд RED / SLO):** http://localhost:3000 (`admin` / `admin123`)

---

## Архітектура системи (Architecture as Code)

Архітектуру спроєктовано за моделлю «4+1» та нотаціями C4 / UML 2.5. Вихідний код моделі Structurizr DSL зберігається у файлі [`docs/architecture/workspace.dsl`](docs/architecture/workspace.dsl).

### 1. C4 Level 1 — System Context Diagram
![System Context Diagram](docs/architecture/system-context.png)

### 2. C4 Level 2 — Container Diagram
![Container Diagram](docs/architecture/containers.png)

### 3. Модель 4+1 — Deployment View
![Deployment View](docs/architecture/deployment.png)

---

## Реєстр архітектурних рішень (ADR)

* [ADR-001: Модульно-сервісна архітектура на базі .NET 10 із окремим фоновим воркером](docs/adr/ADR-001-modular-monolith-and-worker.md)
* [ADR-002: PostgreSQL 16 як основна реляційна база даних](docs/adr/ADR-002-postgresql-database.md)
* [ADR-003: Легковагові Alpine-образи та мережева ізоляція у Docker Compose](docs/adr/ADR-003-base-images-and-network-isolation.md)
* [ADR-004: Конвеєр CI/CD у GitHub Actions, тегування образів та Quality Gates (Trivy, hadolint)](docs/adr/ADR-004-ci-cd-and-artifact-versioning.md)
* [ADR-005: Інфраструктура як код (Terraform) та управління конфігураціями (Ansible)](docs/adr/ADR-005-infrastructure-as-code-and-configuration-management.md)
* [ADR-006: Система спостережуваності Prometheus + Grafana та Telegram Alerting](docs/adr/ADR-006-cicd-and-observability.md)

---

## Тестування та перевірка відмовостійкості

* **Запуск модульних тестів (xUnit):**
  ```bash
  dotnet test tests/FridgeChef.Tests/FridgeChef.Tests.csproj --configuration Release
  ```
* **Імітація збою API для перевірки Telegram-алертингу (SLA < 30 с):**
  ```bash
  docker stop fridgechef-api
  # Після отримання сповіщення [FIRING] у Telegram відновіть роботу:
  docker start fridgechef-api
  ```
