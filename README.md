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
